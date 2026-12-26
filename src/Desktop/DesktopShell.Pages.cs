using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace Shitie
{
    internal sealed partial class DesktopShell
    {
        private string sidePageKind,organizingId;
        internal TextBox TagInput {get;private set;}
        private ContextMenu StyledMenu(){ContextMenu menu=new ContextMenu();menu.Resources.MergedDictionaries.Add(Window.Resources);return menu;}
        private Button SmallChip(string text){return new Button{Content=text,FontSize=10,Padding=new Thickness(7,4,7,4),Margin=new Thickness(0,0,5,5),Background=new SolidColorBrush(Color.FromRgb(236,244,239))};}
        private void ShowSidePage(string title,string kind,UIElement body,bool actions)
        {
            sidePageKind=kind;Find<TextBlock>("PreviewTitle").Text=title;Find<TextBlock>("PreviewMeta").Text="";Find<WrapPanel>("PreviewTags").Children.Clear();
            Find<ScrollViewer>("TextScroll").Visibility=Visibility.Collapsed;Find<System.Windows.Controls.Image>("PreviewImage").Visibility=Visibility.Collapsed;Find<TextBlock>("Loading").Visibility=Visibility.Collapsed;
            DockPanel root=new DockPanel();Button close=new Button{Content="×",HorizontalAlignment=HorizontalAlignment.Right,Padding=new Thickness(8,2,8,2),FontSize=18,ToolTip="返回预览"};close.Click+=delegate{CloseSidePage();RenderSelection();};DockPanel.SetDock(close,Dock.Top);root.Children.Add(close);
            root.Children.Add(new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});Find<ContentControl>("SidePage").Content=root;Find<ContentControl>("SidePage").Visibility=Visibility.Visible;
            Find<Grid>("PreviewActions").Visibility=actions?Visibility.Visible:Visibility.Collapsed;Find<Border>("DeleteConfirm").Visibility=Visibility.Collapsed;
        }
        private void CloseSidePage()
        {
            sidePageKind=null;organizingId=null;TagInput=null;Find<ContentControl>("SidePage").Visibility=Visibility.Collapsed;Find<ContentControl>("SidePage").Content=null;Find<Grid>("PreviewActions").Visibility=Visibility.Visible;
        }
        private void EditOrganization()
        {
            if(Selected==null)return;if(sidePageKind=="organize"){CloseSidePage();RenderSelection();return;}organizingId=null;sidePageKind="organize";RefreshOrganizationPage();
        }
        private void RefreshOrganizationPage()
        {
            if(Selected==null){CloseSidePage();return;}ClipEntry entry=Selected.Entry;
            if(organizingId==entry.Id){Find<TextBlock>("PreviewTitle").Text="分组和标签";return;}organizingId=entry.Id;
            StackPanel body=new StackPanel();body.Children.Add(new TextBlock{Text=Selected.Title,TextTrimming=TextTrimming.CharacterEllipsis,Foreground=Brushes.Gray,Margin=new Thickness(0,0,0,18)});
            body.Children.Add(new TextBlock{Text="分组",Margin=new Thickness(0,0,0,7)});ComboBox combo=new ComboBox{Height=34};combo.Items.Add("未分组");foreach(string name in groups.Names)combo.Items.Add(name);combo.SelectedItem=String.IsNullOrEmpty(entry.Group)?"未分组":entry.Group;body.Children.Add(combo);
            combo.SelectionChanged+=delegate{try{SetOrganization(entry,combo.SelectedItem.ToString(),entry.Tags??new List<string>());}catch(Exception ex){Feedback(ex.Message,true);}};
            body.Children.Add(new TextBlock{Text="标签",Margin=new Thickness(0,20,0,8)});WrapPanel chips=new WrapPanel();body.Children.Add(chips);
            Action render=null;render=delegate{chips.Children.Clear();foreach(string value in entry.Tags??new List<string>()){string tag=value;Button chip=SmallChip("#"+tag+"  ×");chip.Click+=delegate{try{SetOrganization(entry,entry.Group,entry.Tags.Where(t=>t!=tag));render();}catch(Exception ex){Feedback(ex.Message,true);}};chips.Children.Add(chip);}};render();
            TagInput=new TextBox{Height=34,Background=new SolidColorBrush(Color.FromRgb(244,247,245)),Padding=new Thickness(8,5,8,5)};TextBox input=TagInput;body.Children.Add(input);
            body.Children.Add(new TextBlock{Text="输入标签，回车添加 · 自动保存",FontSize=10,Foreground=Brushes.Gray,Margin=new Thickness(0,7,0,0)});
            input.KeyDown+=delegate(object sender,KeyEventArgs e){if(e.Key!=Key.Enter)return;e.Handled=true;try{SetOrganization(entry,entry.Group,(entry.Tags??new List<string>()).Concat(new[]{input.Text}));input.Clear();render();input.Focus();}catch(Exception ex){Feedback(ex.Message,true);}};
            ShowSidePage("分组和标签","organize",body,true);
        }
        private void ShowDetails()
        {
            if(Selected==null)return;ClipEntry entry=Selected.Entry;StackPanel body=new StackPanel();
            body.Children.Add(new TextBlock{Text="保存时间  "+entry.Created.ToString("yyyy-MM-dd HH:mm:ss"),Margin=new Thickness(0,0,0,15)});
            body.Children.Add(new TextBlock{Text=entry.Notes.Count==0?"内容已保存":String.Join("\n",entry.Notes.ToArray()),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,18)});
            body.Children.Add(new Expander{Header="兼容格式",Content=new TextBlock{Text=String.Join("\n",entry.Formats.Select(f=>f.Name).ToArray()),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(6,10,0,10)}});
            Button folder=new Button{Content="打开保存位置",HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,20,0,0)};folder.Click+=delegate{try{Process.Start("explorer.exe",store.EntryPath(entry));}catch(Exception ex){Feedback(ex.Message,true);}};body.Children.Add(folder);ShowSidePage("保存详情","details",body,false);
        }
        private void OpenSettings()
        {
            if(sidePageKind=="settings"){CloseSidePage();RenderSelection();return;}StackPanel body=new StackPanel();
            body.Children.Add(new TextBlock{Text="偏好",FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,16)});
            CheckBox startup=new CheckBox{Content="登录时启动拾贴",Margin=new Thickness(0,0,0,18)};using(RegistryKey key=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))startup.IsChecked=key!=null&&key.GetValue("Shitie")!=null;
            startup.Click+=delegate{try{using(RegistryKey key=Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))if(startup.IsChecked==true)key.SetValue("Shitie","\""+System.Windows.Forms.Application.ExecutablePath+"\" --background");else key.DeleteValue("Shitie",false);Feedback("设置已保存",false);}catch(Exception ex){Feedback(ex.Message,true);}};body.Children.Add(startup);
            string location=store.Root.Replace(System.IO.Path.GetTempPath().TrimEnd(System.IO.Path.DirectorySeparatorChar),"%TEMP%").Replace(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"%LOCALAPPDATA%");
            body.Children.Add(new TextBlock{Text="本机存储",FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,14,0,10)});body.Children.Add(new TextBlock{Text=location,TextWrapping=TextWrapping.Wrap,FontSize=11,Foreground=Brushes.Gray});
            Button open=new Button{Content="打开文件夹",HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,10,0,20)};open.Click+=delegate{try{Process.Start("explorer.exe",store.Root);}catch(Exception ex){Feedback(ex.Message,true);}};body.Children.Add(open);
            body.Children.Add(new TextBlock{Text="历史只保存在本机，敏感内容也可能被记录。",TextWrapping=TextWrapping.Wrap,FontSize=11,Foreground=Brushes.Gray});body.Children.Add(new TextBlock{Text="拾贴 "+typeof(DesktopShell).Assembly.GetName().Version.ToString(3),Margin=new Thickness(0,28,0,12),Foreground=Brushes.Gray});
            Button github=new Button{Content="项目主页",HorizontalAlignment=HorizontalAlignment.Left};github.Click+=delegate{Process.Start("https://github.com/lidongsheng123456/shitie");};body.Children.Add(github);
            ShowSidePage("设置","settings",body,false);
        }
    }
}
