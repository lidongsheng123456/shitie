using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Shitie
{
    internal sealed partial class DesktopShell
    {
        private bool refreshingGroups;
        private bool groupOperationRunning;
        private string renamingGroup;
        private sealed class GroupOption { internal string Key; public override string ToString(){return Key.Length==0?"未分组":Key;} }
        private void WireOrganization()
        {
            foreach(Button button in Find<StackPanel>("Filters").Children)
            {
                UIElement icon=button.Content as UIElement;button.Content=null;StackPanel row=new StackPanel{Orientation=Orientation.Horizontal};
                if(icon!=null){((FrameworkElement)icon).Margin=new Thickness(0,0,12,0);row.Children.Add(icon);}
                row.Children.Add(new TextBlock{Text=button.Tag.ToString(),VerticalAlignment=VerticalAlignment.Center,FontSize=12});button.Content=row;button.Height=36;button.Margin=new Thickness(0,0,0,4);
            }
            Find<Button>("AddGroup").Click+=delegate{BeginGroupName(null);};
            Find<TextBox>("GroupName").KeyDown+=delegate(object sender,KeyEventArgs e)
            {
                if(e.Key!=Key.Enter)return;e.Handled=true;string name=Find<TextBox>("GroupName").Text.Trim();
                try{groups.Add(name);if(renamingGroup!=null&&renamingGroup!=name)MoveGroup(renamingGroup,name);else{RefreshGroups();Feedback("分组已创建",false);}Find<Border>("GroupNameEditor").Visibility=Visibility.Collapsed;}
                catch(Exception ex){Feedback(ex.Message,true);}
            };
            Find<ListBox>("Groups").SelectionChanged+=delegate
            {
                if(refreshingGroups)return;GroupOption selected=Find<ListBox>("Groups").SelectedItem as GroupOption;activeGroup=selected==null?null:selected.Key;category="全部";
                foreach(Button button in Find<StackPanel>("Filters").Children)button.Background=Brushes.Transparent;view.Refresh();UpdateCount();
            };
            Find<ListBox>("Groups").PreviewMouseRightButtonDown+=delegate(object sender,MouseButtonEventArgs e){ListBox list=Find<ListBox>("Groups");ListBoxItem item=ItemsControl.ContainerFromElement(list,e.OriginalSource as DependencyObject) as ListBoxItem;if(item!=null)list.SelectedItem=item.Content;};
            ContextMenu menu=StyledMenu();MenuItem rename=new MenuItem{Header="重命名分组"};rename.Click+=delegate{GroupOption g=Find<ListBox>("Groups").SelectedItem as GroupOption;if(g!=null&&g.Key.Length>0)BeginGroupName(g.Key);};
            MenuItem remove=new MenuItem{Header="删除分组"};remove.Click+=delegate
            {
                GroupOption g=Find<ListBox>("Groups").SelectedItem as GroupOption;if(g==null||g.Key.Length==0)return;string name=g.Key;
                StackPanel body=new StackPanel();body.Children.Add(new TextBlock{Text="内容会移回未分组，历史不会删除。",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,18)});
                Button confirm=new Button{Content="删除分组",Background=Brushes.MistyRose};confirm.Click+=delegate{MoveGroup(name,"");CloseSidePage();RenderSelection();};body.Children.Add(confirm);ShowSidePage("删除「"+name+"」","group-delete",body,false);
            };menu.Items.Add(rename);menu.Items.Add(remove);Find<ListBox>("Groups").ContextMenu=menu;RefreshGroups();
        }
        private void BeginGroupName(string original)
        {
            if(groupOperationRunning){Feedback("正在整理分组，请稍后",false);return;}
            renamingGroup=original;Find<Border>("GroupNameEditor").Visibility=Visibility.Visible;Find<TextBox>("GroupName").Text=original??"";Find<TextBox>("GroupName").Focus();Find<TextBox>("GroupName").SelectAll();
        }
        private void RefreshGroups()
        {
            refreshingGroups=true;ListBox list=Find<ListBox>("Groups");list.Items.Clear();list.Items.Add(new GroupOption{Key=""});
            foreach(string name in groups.Names)list.Items.Add(new GroupOption{Key=name});foreach(GroupOption item in list.Items)if(activeGroup!=null&&item.Key==activeGroup)list.SelectedItem=item;refreshingGroups=false;
        }
        internal void SetOrganization(ClipEntry entry,string group,IEnumerable<string> tags)
        {
            group=(group??"").Trim();if(group=="未分组")group="";
            List<string> values=tags.Select(t=>t.Trim().TrimStart('#')).Where(t=>t.Length>0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if(values.Count>12||values.Any(t=>t.Length>32))throw new ArgumentException("最多12个标签，每个最多32字");if(group.Length>0)groups.Add(group);
            string old=entry.Group;var previous=entry.Tags;entry.Group=group;entry.Tags=values;
            try{store.Update(entry);}catch{entry.Group=old;entry.Tags=previous;throw;}Saved(entry);Feedback("分组和标签已保存",false);
        }
        private void RenderTags(ClipEntry entry)
        {
            foreach(string value in entry.Tags??new List<string>()){string tag=value;Button chip=SmallChip("#"+tag);chip.Click+=delegate{Find<TextBox>("Search").Text="#"+tag;};Find<WrapPanel>("PreviewTags").Children.Add(chip);}
        }
        private void MoveGroup(string old,string next)
        {
            if(groupOperationRunning){Feedback("正在整理分组，请稍后",false);return;}groupOperationRunning=true;
            Feedback("正在整理分组…",false);Task.Run(delegate
            {
                try{foreach(ClipEntry entry in store.Load().Where(e=>e.Group==old)){entry.Group=next;store.Update(entry);}Dispatch(delegate{groups.Remove(old);activeGroup=next;updatingView=true;cards.Clear();foreach(ClipEntry entry in store.Load().OrderByDescending(e=>e.Created).GroupBy(TextCoalescer.Key).Select(g=>g.First()))cards.Add(new ClipCard(entry,store,Window.Dispatcher));RefreshGroups();view.Refresh();UpdateCount();updatingView=false;groupOperationRunning=false;RenderSelection();Feedback("分组已更新",false);});}
                catch(Exception ex){Dispatch(delegate{groupOperationRunning=false;Feedback(ex.Message,true);});}
            });
        }
    }
}
