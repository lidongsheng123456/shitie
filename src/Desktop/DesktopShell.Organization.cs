using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Shitie
{
    internal sealed partial class DesktopShell
    {
        private bool refreshingGroups;
        private sealed class GroupOption
        {
            internal string Key;
            public override string ToString() { return (Key.Length==0?"未分组":Key); }
        }
        private void WireOrganization()
        {
            foreach(Button button in Find<StackPanel>("Filters").Children)
            {
                UIElement icon=button.Content as UIElement; button.Content=null;
                StackPanel row=new StackPanel {Orientation=Orientation.Horizontal};
                if(icon!=null){(icon as FrameworkElement).Margin=new Thickness(0,0,12,0);row.Children.Add(icon);}
                row.Children.Add(new TextBlock {Text=button.Tag.ToString(),VerticalAlignment=VerticalAlignment.Center,FontSize=12});
                button.Content=row;button.Height=36;button.Margin=new Thickness(0,0,0,4);
            }
            Find<Button>("AddGroup").Click+=delegate
            {
                string name=Prompt("新建分组","");if(name==null)return;
                try{groups.Add(name);RefreshGroups();Feedback("分组已创建",false);}catch(Exception ex){Feedback(ex.Message,true);}
            };
            Find<ListBox>("Groups").SelectionChanged+=delegate
            {
                if(refreshingGroups)return;
                GroupOption selected=Find<ListBox>("Groups").SelectedItem as GroupOption;
                activeGroup=selected==null?null:selected.Key;category="全部";
                foreach(Button button in Find<StackPanel>("Filters").Children)button.Background=Brushes.Transparent;
                view.Refresh();UpdateCount();
            };
            ContextMenu menu=new ContextMenu();
            MenuItem rename=new MenuItem {Header="重命名分组"};rename.Click+=delegate{ManageGroup(false);};
            MenuItem remove=new MenuItem {Header="删除分组"};remove.Click+=delegate{ManageGroup(true);};
            menu.Items.Add(rename);menu.Items.Add(remove);Find<ListBox>("Groups").ContextMenu=menu;
            RefreshGroups();
        }
        private void RefreshGroups()
        {
            if(Find<ListBox>("Groups")==null)return;
            refreshingGroups=true;var list=Find<ListBox>("Groups");list.Items.Clear();
            list.Items.Add(new GroupOption {Key=""});
            foreach(string name in groups.Names)list.Items.Add(new GroupOption {Key=name});
            foreach(GroupOption item in list.Items)if(activeGroup!=null&&item.Key==activeGroup)list.SelectedItem=item;
            refreshingGroups=false;
        }
        internal void SetOrganization(ClipEntry entry,string group,IEnumerable<string> tags)
        {
            group=(group??"").Trim();if(group=="未分组")group="";
            List<string> values=tags.Select(t=>t.Trim().TrimStart('#')).Where(t=>t.Length>0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if(values.Count>12||values.Any(t=>t.Length>32))throw new ArgumentException("最多12个标签，每个最多32字");
            if(group.Length>0)groups.Add(group);
            string old=entry.Group;var oldTags=entry.Tags;entry.Group=group;entry.Tags=values;
            try{store.Update(entry);}catch{entry.Group=old;entry.Tags=oldTags;throw;}
            Saved(entry);Feedback("分组和标签已保存",false);
        }
        private void EditOrganization()
        {
            if(Selected==null)return;ClipEntry entry=Selected.Entry;
            Window dialog=Dialog("分组和标签",430,360);StackPanel root=new StackPanel {Margin=new Thickness(24)};dialog.Content=root;
            root.Children.Add(new TextBlock {Text="分组",Margin=new Thickness(0,0,0,8)});
            ComboBox combo=new ComboBox {IsEditable=true,Height=34,Text=String.IsNullOrEmpty(entry.Group)?"未分组":entry.Group};
            combo.Items.Add("未分组");foreach(string name in groups.Names)combo.Items.Add(name);root.Children.Add(combo);
            root.Children.Add(new TextBlock {Text="标签",Margin=new Thickness(0,20,0,8)});
            List<string> tags=new List<string>(entry.Tags??new List<string>());WrapPanel chips=new WrapPanel();root.Children.Add(chips);
            Action render=null;render=delegate
            {
                chips.Children.Clear();foreach(string value in tags.ToArray())
                {
                    string tag=value;Button chip=new Button {Content="#"+tag+"  ×",Margin=new Thickness(0,0,5,5),Padding=new Thickness(8,4,8,4),Background=new SolidColorBrush(Color.FromRgb(232,242,236)),FontSize=11};
                    chip.Click+=delegate{tags.Remove(tag);render();};chips.Children.Add(chip);
                }
            };render();
            TextBox input=new TextBox {Height=32,Background=new SolidColorBrush(Color.FromRgb(245,247,246)),Margin=new Thickness(0,5,0,0),ToolTip="输入标签，按回车添加"};root.Children.Add(input);
            input.KeyDown+=delegate(object sender,System.Windows.Input.KeyEventArgs e)
            {
                if(e.Key!=System.Windows.Input.Key.Enter)return;string value=input.Text.Trim().TrimStart('#');
                if(value.Length>0&&value.Length<=32&&tags.Count<12&&!tags.Contains(value))tags.Add(value);
                input.Clear();render();e.Handled=true;
            };
            Button save=new Button {Content="保存",Height=36,Margin=new Thickness(0,18,0,0),Background=new SolidColorBrush(Color.FromRgb(33,119,97)),Foreground=Brushes.White};root.Children.Add(save);
            save.Click+=delegate
            {
                try{if(input.Text.Trim().Length>0)tags.Add(input.Text.Trim());SetOrganization(entry,combo.Text,tags);dialog.Close();}
                catch(Exception ex){MessageBox.Show(dialog,ex.Message,"无法保存");}
            };dialog.ShowDialog();
        }
        private void RenderTags(ClipEntry entry)
        {
            foreach(string value in entry.Tags??new List<string>())
            {
                string tag=value;Button chip=new Button {Content="#"+tag,FontSize=10,Padding=new Thickness(7,3,7,3),Margin=new Thickness(0,0,5,4),Background=new SolidColorBrush(Color.FromRgb(236,244,239))};
                chip.Click+=delegate{Find<TextBox>("Search").Text="#"+tag;};Find<WrapPanel>("PreviewTags").Children.Add(chip);
            }
        }
        private Window Dialog(string title,double width,double height)
        {
            Window dialog=new Window {Owner=Window,Title=title,Width=width,Height=height,MaxHeight=650,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,ResizeMode=ResizeMode.NoResize,Background=Brushes.White,FontFamily=Window.FontFamily,Icon=Window.Icon};
            dialog.Resources.MergedDictionaries.Add(Window.Resources);return dialog;
        }
        private string Prompt(string title,string initial)
        {
            Window dialog=Dialog(title,360,170);StackPanel root=new StackPanel {Margin=new Thickness(22)};dialog.Content=root;
            TextBox input=new TextBox {Text=initial,Height=34,Background=new SolidColorBrush(Color.FromRgb(242,246,243)),Padding=new Thickness(8,4,8,4)};root.Children.Add(input);
            Button save=new Button {Content="确定",Height=32,Margin=new Thickness(0,13,0,0),IsDefault=true};root.Children.Add(save);string result=null;
            save.Click+=delegate{result=input.Text.Trim();dialog.Close();};dialog.Loaded+=delegate{input.Focus();input.SelectAll();};dialog.ShowDialog();return result;
        }
        private void ManageGroup(bool remove)
        {
            GroupOption selected=Find<ListBox>("Groups").SelectedItem as GroupOption;if(selected==null||selected.Key.Length==0)return;
            string old=selected.Key;string next=remove?"":Prompt("重命名分组",old);if(next==null||next==old)return;
            if(remove&&MessageBox.Show("分组内内容将移回未分组，历史不会删除。","删除分组",MessageBoxButton.OKCancel)!=MessageBoxResult.OK)return;
            try{if(!remove)groups.Add(next);}catch(Exception ex){Feedback(ex.Message,true);return;}
            Feedback("正在整理分组…",false);
            Task.Run(delegate
            {
                try
                {
                    foreach(ClipEntry entry in store.Load().Where(e=>e.Group==old)){entry.Group=next;store.Update(entry);}
                    Dispatch(delegate{groups.Remove(old);activeGroup=next;cards.Clear();foreach(ClipEntry e in store.Load().OrderByDescending(e=>e.Created).GroupBy(TextCoalescer.Key).Select(g=>g.First()))cards.Add(new ClipCard(e,store,Window.Dispatcher));RefreshGroups();view.Refresh();UpdateCount();Feedback("分组已更新",false);});
                }
                catch(Exception ex){Dispatch(delegate{Feedback(ex.Message,true);});}
            });
        }
    }
}
