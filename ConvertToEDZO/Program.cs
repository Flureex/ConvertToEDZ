using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Media.Imaging;
using ConvertToEDZO.Models;
using ConvertToEDZO.Services;

[assembly: AssemblyTitle("ConvertToEDZO")]
[assembly: AssemblyDescription("YouTube, Instagram, TikTok Toplu MP3/MP4 İndirici ve Dönüştürücü")]
[assembly: AssemblyProduct("ConvertToEDZO")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]

namespace ConvertToEDZO
{
    public static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            var app = new Application();
            app.Run(new MainWindow());
        }
    }

    public class MainWindow : Window
    {
        public ObservableCollection<MediaTaskItem> TaskQueue { get; private set; }
        private readonly MediaConverterService _service = new MediaConverterService();
        private CancellationTokenSource _cts;
        private bool _isWorking;
        private string _outputDirectory;

        private TextBox TxtLinksInput;
        private Button BtnAddLinks, BtnPasteLinks, BtnAddLocalFiles, BtnClearList, BtnEngines, BtnApplyAll, BtnChooseFolder, BtnCancel, BtnStartAll;
        private ComboBox CmbGlobalFormat, CmbGlobalQuality, CmbParallelCount;
        private TextBlock TxtQueueCount, TxtOutputFolder, TxtStatusSummary, TxtStartBtnLabel, TxtEngineStatus;
        private Border EmptyStatePanel, ListPanel, DragOverlay;
        private ItemsControl TasksItemsControl;
        private CheckBox ChkAskFolderEveryTime, ChkOpenFolderWhenDone;
        private ProgressBar GlobalProgressBar;

        public MainWindow()
        {
            TaskQueue = new ObservableCollection<MediaTaskItem>();
            _outputDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "ConvertToEDZO");

            Title = "ConvertToEDZO — Toplu YouTube / Instagram / TikTok MP3 & MP4 Dönüştürücü";
            Height = 740;
            Width = 1200;
            MinHeight = 600;
            MinWidth = 980;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString("#0F172A");
            AllowDrop = true;

            LoadEmbeddedIcon();
            InitializeLayout();

            DragEnter += Window_DragEnter;
            DragLeave += Window_DragLeave;
            Drop += Window_Drop;

            RefreshEngineStatus();
            UpdateUiState();
        }

        private void LoadEmbeddedIcon()
        {
            try
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("ConvertToEDZO.app_edzo.ico"))
                {
                    if (s != null)
                    {
                        var decoder = new IconBitmapDecoder(s, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
                        if (decoder.Frames.Count > 0) Icon = decoder.Frames[0];
                    }
                }
            }
            catch { }
        }

        private void InitializeLayout()
        {
            string xaml = @"
<Grid xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
      xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
      Margin='20'>
    <Grid.Resources>
        <BooleanToVisibilityConverter x:Key='BoolToVis'/>
        <Style x:Key='PrimaryButtonStyle' TargetType='Button'>
            <Setter Property='Background' Value='#E11D48'/><Setter Property='Foreground' Value='White'/><Setter Property='FontWeight' Value='SemiBold'/><Setter Property='FontSize' Value='14'/><Setter Property='Padding' Value='22,12'/><Setter Property='BorderThickness' Value='0'/><Setter Property='Cursor' Value='Hand'/>
            <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'><Border x:Name='border' Background='{TemplateBinding Background}' CornerRadius='8' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='border' Property='Background' Value='#F43F5E'/></Trigger><Trigger Property='IsPressed' Value='True'><Setter TargetName='border' Property='Background' Value='#BE123C'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter TargetName='border' Property='Background' Value='#334155'/><Setter Property='Foreground' Value='#64748B'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
        </Style>
        <Style x:Key='SecondaryButtonStyle' TargetType='Button'>
            <Setter Property='Background' Value='#1E293B'/><Setter Property='Foreground' Value='#E2E8F0'/><Setter Property='BorderBrush' Value='#334155'/><Setter Property='BorderThickness' Value='1'/><Setter Property='FontWeight' Value='Medium'/><Setter Property='FontSize' Value='12'/><Setter Property='Padding' Value='12,7'/><Setter Property='Cursor' Value='Hand'/>
            <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'><Border x:Name='border' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='7' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='border' Property='Background' Value='#334155'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.45'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
        </Style>
        <Style x:Key='IconButtonStyle' TargetType='Button'>
            <Setter Property='Background' Value='Transparent'/><Setter Property='Foreground' Value='#94A3B8'/><Setter Property='BorderThickness' Value='0'/><Setter Property='Cursor' Value='Hand'/><Setter Property='Padding' Value='8,4'/>
            <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'><Border x:Name='border' Background='{TemplateBinding Background}' CornerRadius='6' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='border' Property='Background' Value='#334155'/><Setter Property='Foreground' Value='#F87171'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
        </Style>
    </Grid.Resources>

    <Grid.RowDefinitions><RowDefinition Height='Auto'/><RowDefinition Height='Auto'/><RowDefinition Height='Auto'/><RowDefinition Height='*'/><RowDefinition Height='Auto'/></Grid.RowDefinitions>

    <Border Grid.Row='0' Background='#1E293B' CornerRadius='12' Padding='16,12' BorderBrush='#334155' BorderThickness='1' Margin='0,0,0,12'>
        <Grid>
            <Grid.ColumnDefinitions><ColumnDefinition Width='Auto'/><ColumnDefinition Width='*'/><ColumnDefinition Width='Auto'/></Grid.ColumnDefinitions>
            <StackPanel Grid.Column='0' Orientation='Horizontal' VerticalAlignment='Center'>
                <Border CornerRadius='9' Width='48' Height='42' Margin='0,0,14,0'>
                    <Border.Background><LinearGradientBrush StartPoint='0,0' EndPoint='1,1'><GradientStop Color='#E11D48' Offset='0'/><GradientStop Color='#4F46E5' Offset='1'/></LinearGradientBrush></Border.Background>
                    <TextBlock Text='EDZO' Foreground='White' FontWeight='ExtraBold' FontSize='14' HorizontalAlignment='Center' VerticalAlignment='Center'/>
                </Border>
                <StackPanel VerticalAlignment='Center'>
                    <StackPanel Orientation='Horizontal' VerticalAlignment='Center'>
                        <TextBlock Text='ConvertToEDZO' Foreground='#F8FAFC' FontSize='20' FontWeight='Bold'/>
                        <Border Background='#064E3B' CornerRadius='5' Padding='8,2' Margin='10,0,0,0' VerticalAlignment='Center'><TextBlock Text='YOUTUBE • INSTAGRAM • TIKTOK • LOCAL' Foreground='#34D399' FontSize='10' FontWeight='Bold'/></Border>
                    </StackPanel>
                    <TextBlock Text='Linkleri alt alta yapıştırın, istediğiniz zaman aralığını seçip paralel olarak MP3 veya MP4 indirin' Foreground='#94A3B8' FontSize='12' Margin='0,2,0,0'/>
                </StackPanel>
            </StackPanel>
            <StackPanel Grid.Column='2' Orientation='Horizontal' VerticalAlignment='Center'>
                <Button x:Name='BtnEngines' Style='{StaticResource SecondaryButtonStyle}' Margin='0,0,8,0'><TextBlock x:Name='TxtEngineStatus' Text='⚙ Motorları Kontrol Et'/></Button>
                <Button x:Name='BtnAddLocalFiles' Style='{StaticResource SecondaryButtonStyle}' Margin='0,0,8,0'><TextBlock Text='＋ Video/Ses Dosyası'/></Button>
                <Button x:Name='BtnClearList' Style='{StaticResource SecondaryButtonStyle}'><TextBlock Text='🗑 Temizle'/></Button>
            </StackPanel>
        </Grid>
    </Border>

    <Border Grid.Row='1' Background='#162032' CornerRadius='10' Padding='14,12' BorderBrush='#26354D' BorderThickness='1' Margin='0,0,0,12'>
        <Grid>
            <Grid.ColumnDefinitions><ColumnDefinition Width='*'/><ColumnDefinition Width='Auto'/></Grid.ColumnDefinitions>
            <TextBox x:Name='TxtLinksInput' Grid.Column='0' Margin='0,0,12,0' AcceptsReturn='True' VerticalScrollBarVisibility='Auto' Height='62' Padding='10,8' Background='#0F172A' Foreground='#F8FAFC' CaretBrush='#E11D48' BorderBrush='#334155' BorderThickness='1' FontSize='12'/>
            <StackPanel Grid.Column='1' VerticalAlignment='Center'>
                <Button x:Name='BtnAddLinks' Style='{StaticResource PrimaryButtonStyle}' Padding='16,8' Margin='0,0,0,6'><TextBlock Text='＋ Linkleri Kuyruğa Ekle' FontSize='13'/></Button>
                <Button x:Name='BtnPasteLinks' Style='{StaticResource SecondaryButtonStyle}' Padding='12,6'><TextBlock Text='📋 Panodan Yapıştır ve Ekle' FontSize='12'/></Button>
            </StackPanel>
        </Grid>
    </Border>

    <Border Grid.Row='2' Background='#162032' CornerRadius='10' Padding='14,9' BorderBrush='#26354D' BorderThickness='1' Margin='0,0,0,12'>
        <Grid>
            <Grid.ColumnDefinitions><ColumnDefinition Width='*'/><ColumnDefinition Width='Auto'/></Grid.ColumnDefinitions>
            <WrapPanel Grid.Column='0' Orientation='Horizontal' VerticalAlignment='Center'>
                <TextBlock Text='Format:' Foreground='#CBD5E1' FontSize='12' FontWeight='SemiBold' VerticalAlignment='Center' Margin='0,0,6,0'/>
                <ComboBox x:Name='CmbGlobalFormat' Width='95' Height='28' VerticalContentAlignment='Center' FontSize='12' FontWeight='SemiBold' Margin='0,0,12,0'>
                    <ComboBoxItem Content='MP3' IsSelected='True'/><ComboBoxItem Content='MP4'/><ComboBoxItem Content='M4A'/><ComboBoxItem Content='WAV'/><ComboBoxItem Content='WEBM'/>
                </ComboBox>
                <TextBlock Text='Video Kalitesi:' Foreground='#CBD5E1' FontSize='12' FontWeight='SemiBold' VerticalAlignment='Center' Margin='0,0,6,0'/>
                <ComboBox x:Name='CmbGlobalQuality' Width='130' Height='28' VerticalContentAlignment='Center' FontSize='12' Margin='0,0,12,0'>
                    <ComboBoxItem Content='En İyi (Best)' IsSelected='True'/><ComboBoxItem Content='1080p HD'/><ComboBoxItem Content='720p HD'/><ComboBoxItem Content='480p'/>
                </ComboBox>
                <Button x:Name='BtnApplyAll' Style='{StaticResource SecondaryButtonStyle}' Padding='10,4' Margin='0,0,16,0'><TextBlock Text='Tümüne Uygula' FontSize='12'/></Button>
                <TextBlock Text='Paralel:' Foreground='#CBD5E1' FontSize='12' FontWeight='SemiBold' VerticalAlignment='Center' Margin='0,0,6,0'/>
                <ComboBox x:Name='CmbParallelCount' Width='115' Height='28' VerticalContentAlignment='Center' FontSize='12'>
                    <ComboBoxItem Content='1 Tek Tek'/><ComboBoxItem Content='2 Aynı Anda'/><ComboBoxItem Content='3 Aynı Anda' IsSelected='True'/><ComboBoxItem Content='4 Aynı Anda'/><ComboBoxItem Content='5 Aynı Anda'/>
                </ComboBox>
            </WrapPanel>
            <Border Grid.Column='1' Background='#1E293B' BorderBrush='#334155' BorderThickness='1' CornerRadius='6' Padding='10,4' VerticalAlignment='Center'>
                <TextBlock x:Name='TxtQueueCount' Text='0 Öğe Kuyrukta' Foreground='#F8FAFC' FontSize='12' FontWeight='SemiBold'/>
            </Border>
        </Grid>
    </Border>

    <Grid Grid.Row='3'>
        <Border x:Name='EmptyStatePanel' Background='#131C2E' BorderBrush='#334155' BorderThickness='2' CornerRadius='14'>
            <StackPanel HorizontalAlignment='Center' VerticalAlignment='Center' MaxWidth='560'>
                <Border Background='#1E293B' Width='72' Height='72' CornerRadius='36' HorizontalAlignment='Center' Margin='0,0,0,14' BorderBrush='#E11D48' BorderThickness='2'>
                    <TextBlock Text='🎵' FontSize='32' HorizontalAlignment='Center' VerticalAlignment='Center'/>
                </Border>
                <TextBlock Text='Linkleri Yukarıya Yapıştırın veya Dosya Bırakın' Foreground='#F8FAFC' FontSize='19' FontWeight='Bold' HorizontalAlignment='Center'/>
                <TextBlock Text='YouTube, Instagram Reels veya TikTok linklerini aynı anda ekleyip, süresini görerek dilediğiniz zaman aralığını MP3 / MP4 olarak indirebilirsiniz.' Foreground='#94A3B8' FontSize='13' TextAlignment='Center' TextWrapping='Wrap' Margin='0,8,0,18'/>
            </StackPanel>
        </Border>

        <Border x:Name='ListPanel' Visibility='Collapsed' Background='#131C2E' BorderBrush='#26354D' BorderThickness='1' CornerRadius='12' Padding='8'>
            <Grid>
                <Grid.RowDefinitions><RowDefinition Height='Auto'/><RowDefinition Height='*'/></Grid.RowDefinitions>
                <Grid Grid.Row='0' Margin='14,6,22,8'>
                    <Grid.ColumnDefinitions><ColumnDefinition Width='36'/><ColumnDefinition Width='84'/><ColumnDefinition Width='*'/><ColumnDefinition Width='155'/><ColumnDefinition Width='90'/><ColumnDefinition Width='120'/><ColumnDefinition Width='175'/><ColumnDefinition Width='82'/></Grid.ColumnDefinitions>
                    <TextBlock Grid.Column='0' Text='#' Foreground='#64748B' FontSize='11' FontWeight='Bold'/>
                    <TextBlock Grid.Column='1' Text='KAYNAK' Foreground='#64748B' FontSize='11' FontWeight='Bold'/>
                    <TextBlock Grid.Column='2' Text='LİNK / BAŞLIK' Foreground='#64748B' FontSize='11' FontWeight='Bold'/>
                    <TextBlock Grid.Column='3' Text='ARALIK (BAŞLA - BİTİŞ)' Foreground='#64748B' FontSize='11' FontWeight='Bold'/>
                    <TextBlock Grid.Column='4' Text='FORMAT' Foreground='#64748B' FontSize='11' FontWeight='Bold'/>
                    <TextBlock Grid.Column='5' Text='KALİTE' Foreground='#64748B' FontSize='11' FontWeight='Bold'/>
                    <TextBlock Grid.Column='6' Text='DURUM' Foreground='#64748B' FontSize='11' FontWeight='Bold'/>
                    <TextBlock Grid.Column='7' Text='İŞLEM' Foreground='#64748B' FontSize='11' FontWeight='Bold' HorizontalAlignment='Right'/>
                </Grid>
                <ScrollViewer Grid.Row='1' VerticalScrollBarVisibility='Auto'>
                    <ItemsControl x:Name='TasksItemsControl'>
                        <ItemsControl.ItemTemplate>
                            <DataTemplate>
                                <Border Background='#1E293B' BorderBrush='#334155' BorderThickness='1' CornerRadius='8' Padding='10,8' Margin='4,3'>
                                    <Grid VerticalAlignment='Center'>
                                        <Grid.ColumnDefinitions><ColumnDefinition Width='36'/><ColumnDefinition Width='84'/><ColumnDefinition Width='*'/><ColumnDefinition Width='155'/><ColumnDefinition Width='90'/><ColumnDefinition Width='120'/><ColumnDefinition Width='175'/><ColumnDefinition Width='82'/></Grid.ColumnDefinitions>
                                        <TextBlock Grid.Column='0' Text='{Binding Index, StringFormat=#{0}}' Foreground='#64748B' FontSize='12' FontWeight='SemiBold' VerticalAlignment='Center'/>
                                        <Border Grid.Column='1' Background='{Binding BadgeBgColor}' CornerRadius='5' Padding='7,3' HorizontalAlignment='Left' VerticalAlignment='Center'><TextBlock Text='{Binding PlatformTag}' Foreground='White' FontSize='10' FontWeight='Bold'/></Border>
                                        <StackPanel Grid.Column='2' VerticalAlignment='Center' Margin='0,0,10,0' ToolTip='{Binding SourceInput}'>
                                            <TextBlock Text='{Binding DisplayTitle}' Foreground='#F8FAFC' FontSize='13' FontWeight='Medium' TextTrimming='CharacterEllipsis'/>
                                            <TextBlock Text='{Binding SourceInput}' Foreground='#64748B' FontSize='10' TextTrimming='CharacterEllipsis'/>
                                        </StackPanel>
                                        <StackPanel Grid.Column='3' VerticalAlignment='Center' Margin='0,0,8,0'>
                                            <TextBlock Text='{Binding DurationDisplay}' Foreground='#38BDF8' FontSize='10' FontWeight='SemiBold' Margin='0,0,0,3'/>
                                            <StackPanel Orientation='Horizontal' VerticalAlignment='Center'>
                                                <TextBox Text='{Binding StartTime, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}' Width='58' Height='24' Background='#0F172A' Foreground='#F8FAFC' CaretBrush='#E11D48' BorderBrush='#334155' BorderThickness='1' FontSize='11' FontFamily='Consolas' HorizontalContentAlignment='Center' VerticalContentAlignment='Center'/>
                                                <TextBlock Text='-' Foreground='#64748B' FontWeight='Bold' Margin='5,0' VerticalAlignment='Center'/>
                                                <TextBox Text='{Binding EndTime, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}' Width='58' Height='24' Background='#0F172A' Foreground='#F8FAFC' CaretBrush='#E11D48' BorderBrush='#334155' BorderThickness='1' FontSize='11' FontFamily='Consolas' HorizontalContentAlignment='Center' VerticalContentAlignment='Center'/>
                                            </StackPanel>
                                        </StackPanel>
                                        <ComboBox Grid.Column='4' ItemsSource='{Binding AvailableFormats}' SelectedItem='{Binding TargetFormat, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}' Width='78' Height='26' FontSize='11' FontWeight='Bold' HorizontalAlignment='Left' VerticalContentAlignment='Center'/>
                                        <ComboBox Grid.Column='5' ItemsSource='{Binding AvailableQualities}' SelectedItem='{Binding Quality, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}' Width='110' Height='26' FontSize='11' HorizontalAlignment='Left' VerticalContentAlignment='Center'/>
                                        <StackPanel Grid.Column='6' VerticalAlignment='Center' Margin='0,0,6,0'>
                                            <Border Background='{Binding StatusBgColor}' CornerRadius='5' Padding='8,3' HorizontalAlignment='Left' ToolTip='{Binding StatusText}'><TextBlock Text='{Binding StatusText}' Foreground='{Binding StatusFgColor}' FontSize='11' FontWeight='SemiBold' TextTrimming='CharacterEllipsis' MaxWidth='160'/></Border>
                                            <ProgressBar Value='{Binding ProgressPercent}' Minimum='0' Maximum='100' Height='4' Margin='0,4,0,0' Background='#0F172A' Foreground='#E11D48' BorderThickness='0'/>
                                        </StackPanel>
                                        <StackPanel Grid.Column='7' Orientation='Horizontal' HorizontalAlignment='Right' VerticalAlignment='Center'>
                                            <Button Name='BtnOpenItem' Style='{StaticResource SecondaryButtonStyle}' Padding='8,3' Margin='0,0,4,0' Tag='{Binding}' Visibility='{Binding CanOpenOutput, Converter={StaticResource BoolToVis}}'><TextBlock Text='Aç' FontSize='11' Foreground='#34D399' FontWeight='Bold'/></Button>
                                            <Button Name='BtnRemoveItem' Style='{StaticResource IconButtonStyle}' Tag='{Binding}'><TextBlock Text='✕' FontSize='13' FontWeight='Bold'/></Button>
                                        </StackPanel>
                                    </Grid>
                                </Border>
                            </DataTemplate>
                        </ItemsControl.ItemTemplate>
                    </ItemsControl>
                </ScrollViewer>
            </Grid>
        </Border>

        <Border x:Name='DragOverlay' Visibility='Collapsed' Background='#CC0F172A' BorderBrush='#E11D48' BorderThickness='3' CornerRadius='14'>
            <StackPanel HorizontalAlignment='Center' VerticalAlignment='Center'>
                <TextBlock Text='🎬' FontSize='48' HorizontalAlignment='Center'/>
                <TextBlock Text='Video veya Ses Dosyalarını Bırakın' Foreground='White' FontSize='22' FontWeight='Bold' Margin='0,10,0,0'/>
            </StackPanel>
        </Border>
    </Grid>

    <Border Grid.Row='4' Background='#1E293B' CornerRadius='12' Padding='16,12' BorderBrush='#334155' BorderThickness='1' Margin='0,12,0,0'>
        <Grid>
            <Grid.ColumnDefinitions><ColumnDefinition Width='*'/><ColumnDefinition Width='Auto'/></Grid.ColumnDefinitions>
            <StackPanel Grid.Column='0' VerticalAlignment='Center' Margin='0,0,16,0'>
                <WrapPanel Orientation='Horizontal' Margin='0,0,0,6' VerticalAlignment='Center'>
                    <TextBlock Text='Kayıt Yeri:' Foreground='#94A3B8' FontSize='12' VerticalAlignment='Center' Margin='0,0,6,0'/>
                    <TextBlock x:Name='TxtOutputFolder' Text='Masaüstü\ConvertToEDZO' Foreground='#F8FAFC' FontSize='12' FontWeight='SemiBold' VerticalAlignment='Center' Margin='0,0,8,0'/>
                    <Button x:Name='BtnChooseFolder' Style='{StaticResource SecondaryButtonStyle}' Padding='8,3' Margin='0,0,14,0'><TextBlock Text='Klasör Seç' FontSize='11'/></Button>
                    <CheckBox x:Name='ChkAskFolderEveryTime' Content='Her seferinde sor' IsChecked='False' Foreground='#CBD5E1' FontSize='12' Margin='0,0,14,0' VerticalContentAlignment='Center'/>
                    <CheckBox x:Name='ChkOpenFolderWhenDone' Content='Bitince klasörü aç' IsChecked='True' Foreground='#CBD5E1' FontSize='12' VerticalContentAlignment='Center'/>
                </WrapPanel>
                <Grid>
                    <Grid.ColumnDefinitions><ColumnDefinition Width='240'/><ColumnDefinition Width='*'/></Grid.ColumnDefinitions>
                    <ProgressBar x:Name='GlobalProgressBar' Grid.Column='0' Height='9' Minimum='0' Maximum='100' Value='0' Background='#0F172A' Foreground='#E11D48' BorderThickness='0' VerticalAlignment='Center'/>
                    <TextBlock x:Name='TxtStatusSummary' Grid.Column='1' Text='Hazır — Linkleri yapıştırıp İndir ve Dönüştür butonuna basın.' Foreground='#94A3B8' FontSize='12' VerticalAlignment='Center' Margin='12,0,0,0' TextTrimming='CharacterEllipsis'/>
                </Grid>
            </StackPanel>
            <StackPanel Grid.Column='1' Orientation='Horizontal' VerticalAlignment='Center'>
                <Button x:Name='BtnCancel' Style='{StaticResource SecondaryButtonStyle}' Visibility='Collapsed' Margin='0,0,10,0' Padding='16,12'><TextBlock Text='⏹ İptal Et' Foreground='#F87171' FontWeight='SemiBold'/></Button>
                <Button x:Name='BtnStartAll' Style='{StaticResource PrimaryButtonStyle}' IsEnabled='False'><TextBlock x:Name='TxtStartBtnLabel' Text='🚀 İNDİR VE DÖNÜŞTÜR'/></Button>
            </StackPanel>
        </Grid>
    </Border>
</Grid>";

            var root = (Grid)XamlReader.Parse(xaml);
            Content = root;

            TxtLinksInput = (TextBox)root.FindName("TxtLinksInput");
            BtnAddLinks = (Button)root.FindName("BtnAddLinks");
            BtnPasteLinks = (Button)root.FindName("BtnPasteLinks");
            BtnAddLocalFiles = (Button)root.FindName("BtnAddLocalFiles");
            BtnClearList = (Button)root.FindName("BtnClearList");
            BtnEngines = (Button)root.FindName("BtnEngines");
            TxtEngineStatus = (TextBlock)root.FindName("TxtEngineStatus");
            CmbGlobalFormat = (ComboBox)root.FindName("CmbGlobalFormat");
            CmbGlobalQuality = (ComboBox)root.FindName("CmbGlobalQuality");
            CmbParallelCount = (ComboBox)root.FindName("CmbParallelCount");
            BtnApplyAll = (Button)root.FindName("BtnApplyAll");
            TxtQueueCount = (TextBlock)root.FindName("TxtQueueCount");
            EmptyStatePanel = (Border)root.FindName("EmptyStatePanel");
            ListPanel = (Border)root.FindName("ListPanel");
            TasksItemsControl = (ItemsControl)root.FindName("TasksItemsControl");
            DragOverlay = (Border)root.FindName("DragOverlay");
            TxtOutputFolder = (TextBlock)root.FindName("TxtOutputFolder");
            BtnChooseFolder = (Button)root.FindName("BtnChooseFolder");
            ChkAskFolderEveryTime = (CheckBox)root.FindName("ChkAskFolderEveryTime");
            ChkOpenFolderWhenDone = (CheckBox)root.FindName("ChkOpenFolderWhenDone");
            GlobalProgressBar = (ProgressBar)root.FindName("GlobalProgressBar");
            TxtStatusSummary = (TextBlock)root.FindName("TxtStatusSummary");
            BtnCancel = (Button)root.FindName("BtnCancel");
            BtnStartAll = (Button)root.FindName("BtnStartAll");
            TxtStartBtnLabel = (TextBlock)root.FindName("TxtStartBtnLabel");

            TxtOutputFolder.Text = _outputDirectory;
            TasksItemsControl.ItemsSource = TaskQueue;
            TasksItemsControl.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnRowButtonClick));

            BtnAddLinks.Click += (s, e) => AddLinksFromTextBox();
            BtnPasteLinks.Click += (s, e) => PasteAndAddLinks();
            BtnAddLocalFiles.Click += (s, e) => PickLocalFiles();
            BtnClearList.Click += (s, e) => { if (!_isWorking) { TaskQueue.Clear(); GlobalProgressBar.Value = 0; UpdateUiState(); } };
            BtnApplyAll.Click += (s, e) => ApplyGlobalSettings();
            BtnChooseFolder.Click += (s, e) => PickOutputFolder();
            BtnEngines.Click += BtnEngines_Click;
            BtnStartAll.Click += BtnStartAll_Click;
            BtnCancel.Click += (s, e) => { if (_cts != null && !_cts.IsCancellationRequested) _cts.Cancel(); };
        }

        private void RefreshEngineStatus()
        {
            bool ready = MediaConverterService.AreEnginesReady();
            TxtEngineStatus.Text = ready ? "✓ Motorlar Hazır (Güncelle)" : "⬇ Motorları İndir (Gerekli)";
            TxtEngineStatus.Foreground = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString(ready ? "#34D399" : "#FBBF24");
        }

        private async void BtnEngines_Click(object sender, RoutedEventArgs e)
        {
            if (_isWorking) return;
            _isWorking = true;
            _cts = new CancellationTokenSource();
            BtnEngines.IsEnabled = false;
            UpdateUiState();
            try
            {
                await _service.DownloadOrUpdateEnginesAsync(new Progress<string>(msg => TxtStatusSummary.Text = msg), _cts.Token);
                TxtStatusSummary.Text = "✓ yt-dlp ve ffmpeg motorları başarıyla hazırlandı!";
                MessageBox.Show("Motorlar (yt-dlp + ffmpeg) başarıyla indirildi ve kullanıma hazır!", "ConvertToEDZO", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex) { TxtStatusSummary.Text = "Motor indirme hatası: " + ex.Message; }
            finally { _isWorking = false; if (_cts != null) _cts.Dispose(); _cts = null; BtnEngines.IsEnabled = true; RefreshEngineStatus(); UpdateUiState(); }
        }

        private void OnRowButtonClick(object sender, RoutedEventArgs e)
        {
            var btn = e.OriginalSource as Button;
            if (btn == null) return;
            var item = btn.Tag as MediaTaskItem;
            if (item == null) return;

            if (btn.Name == "BtnRemoveItem")
            {
                if (_isWorking) return;
                TaskQueue.Remove(item);
                for (int i = 0; i < TaskQueue.Count; i++) TaskQueue[i].Index = i + 1;
                UpdateUiState();
            }
            else if (btn.Name == "BtnOpenItem" && !string.IsNullOrEmpty(item.OutputPath) && File.Exists(item.OutputPath))
            {
                try { Process.Start(new ProcessStartInfo { FileName = item.OutputPath, UseShellExecute = true }); } catch { }
            }
        }

        private void PasteAndAddLinks()
        {
            try
            {
                if (Clipboard.ContainsText())
                {
                    string clip = Clipboard.GetText();
                    if (!string.IsNullOrWhiteSpace(clip))
                    {
                        TxtLinksInput.Text = string.IsNullOrWhiteSpace(TxtLinksInput.Text) ? clip : TxtLinksInput.Text + Environment.NewLine + clip;
                        AddLinksFromTextBox();
                    }
                }
            }
            catch { }
        }

        private void AddLinksFromTextBox()
        {
            if (_isWorking) return;
            var lines = (TxtLinksInput.Text ?? "").Split(new[] { '\r', '\n', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            string fmt = GetComboText(CmbGlobalFormat, "MP3");
            string qual = GetComboText(CmbGlobalQuality, "En İyi (Best)");
            int added = 0;
            foreach (string line in lines)
            {
                string trimmed = line.Trim();
                if (!(trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase))) continue;
                if (TaskQueue.Any(x => string.Equals(x.SourceInput, trimmed, StringComparison.OrdinalIgnoreCase))) continue;
                var item = new MediaTaskItem(trimmed, TaskQueue.Count + 1);
                item.TargetFormat = fmt;
                item.Quality = qual;
                TaskQueue.Add(item);
                _service.FetchVideoInfoAsync(item);
                added++;
            }
            if (added > 0) { TxtLinksInput.Clear(); UpdateUiState(); TxtStatusSummary.Text = string.Format("{0} link kuyruğa eklendi.", added); }
        }

        private void PickLocalFiles()
        {
            if (_isWorking) return;
            var dlg = new Microsoft.Win32.OpenFileDialog { Title = "Video/Ses Dosyaları Seçin", Multiselect = true, Filter = "Medya Dosyaları|*.mp4;*.mkv;*.webm;*.avi;*.mov;*.flv;*.mp3;*.wav;*.m4a;*.ogg;*.flac|Tüm Dosyalar|*.*" };
            if (dlg.ShowDialog(this) == true && dlg.FileNames.Length > 0) AddLocalFiles(dlg.FileNames);
        }

        private void AddLocalFiles(IEnumerable<string> paths)
        {
            string fmt = GetComboText(CmbGlobalFormat, "MP3");
            string qual = GetComboText(CmbGlobalQuality, "En İyi (Best)");
            int added = 0;
            foreach (var p in paths)
            {
                if (!MediaTaskItem.IsSupportedLocalFile(p)) continue;
                string full = Path.GetFullPath(p);
                if (TaskQueue.Any(x => string.Equals(x.SourceInput, full, StringComparison.OrdinalIgnoreCase))) continue;
                var item = new MediaTaskItem(full, TaskQueue.Count + 1) { TargetFormat = fmt, Quality = qual };
                TaskQueue.Add(item);
                added++;
            }
            if (added > 0) UpdateUiState();
        }

        private void ApplyGlobalSettings()
        {
            string fmt = GetComboText(CmbGlobalFormat, "MP3");
            string qual = GetComboText(CmbGlobalQuality, "En İyi (Best)");
            foreach (var item in TaskQueue) { item.TargetFormat = fmt; item.Quality = qual; }
        }

        private void PickOutputFolder()
        {
            using (var dlg = new System.Windows.Forms.FolderBrowserDialog())
            {
                dlg.Description = "Kayıt klasörünü seçin:";
                dlg.SelectedPath = Directory.Exists(_outputDirectory) ? _outputDirectory : Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                dlg.ShowNewFolderButton = true;
                if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.SelectedPath))
                {
                    _outputDirectory = dlg.SelectedPath;
                    TxtOutputFolder.Text = _outputDirectory;
                }
            }
        }

        private static string GetComboText(ComboBox cmb, string fallback)
        {
            var cbi = cmb != null ? cmb.SelectedItem as ComboBoxItem : null;
            return (cbi != null && cbi.Content != null) ? cbi.Content.ToString() : fallback;
        }

        private void UpdateUiState()
        {
            bool hasItems = TaskQueue.Count > 0;
            EmptyStatePanel.Visibility = hasItems ? Visibility.Collapsed : Visibility.Visible;
            ListPanel.Visibility = hasItems ? Visibility.Visible : Visibility.Collapsed;
            TxtQueueCount.Text = string.Format("{0} Öğe Kuyrukta", TaskQueue.Count);
            BtnStartAll.IsEnabled = hasItems && !_isWorking;
            BtnAddLinks.IsEnabled = !_isWorking;
            BtnPasteLinks.IsEnabled = !_isWorking;
            BtnAddLocalFiles.IsEnabled = !_isWorking;
            BtnClearList.IsEnabled = hasItems && !_isWorking;
            BtnCancel.Visibility = _isWorking ? Visibility.Visible : Visibility.Collapsed;
            if (!_isWorking) TxtStartBtnLabel.Text = hasItems ? string.Format("🚀 {0} ÖĞEYİ İNDİR VE DÖNÜŞTÜR", TaskQueue.Count) : "🚀 İNDİR VE DÖNÜŞTÜR";
        }

        private void Window_DragEnter(object sender, DragEventArgs e)
        {
            if (_isWorking) return;
            if (e.Data.GetDataPresent(DataFormats.FileDrop)) { e.Effects = DragDropEffects.Copy; DragOverlay.Visibility = Visibility.Visible; }
            else e.Effects = DragDropEffects.None;
            e.Handled = true;
        }

        private void Window_DragLeave(object sender, DragEventArgs e) { DragOverlay.Visibility = Visibility.Collapsed; e.Handled = true; }

        private void Window_Drop(object sender, DragEventArgs e)
        {
            DragOverlay.Visibility = Visibility.Collapsed;
            if (_isWorking) return;
            var paths = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (paths != null && paths.Length > 0) AddLocalFiles(paths);
            e.Handled = true;
        }

        private async void BtnStartAll_Click(object sender, RoutedEventArgs e)
        {
            if (_isWorking || TaskQueue.Count == 0) return;

            bool needsYtDlp = TaskQueue.Any(x => !x.IsLocalFile);
            if ((needsYtDlp && !MediaConverterService.AreEnginesReady()) || MediaConverterService.FindFfmpegPath() == null)
            {
                if (MessageBox.Show("Motorlar (yt-dlp + ffmpeg) henüz kurulu değil. Şimdi otomatik indirilsin mi?", "ConvertToEDZO", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
                _isWorking = true; _cts = new CancellationTokenSource(); UpdateUiState();
                try { await _service.DownloadOrUpdateEnginesAsync(new Progress<string>(m => TxtStatusSummary.Text = m), _cts.Token); RefreshEngineStatus(); }
                catch (Exception ex) { MessageBox.Show("Motorlar indirilemedi:\n" + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error); _isWorking = false; _cts.Dispose(); _cts = null; UpdateUiState(); return; }
                _isWorking = false; _cts.Dispose(); _cts = null;
            }

            if (ChkAskFolderEveryTime.IsChecked == true) PickOutputFolder();

            int parallel = 3;
            string pText = GetComboText(CmbParallelCount, "3");
            if (pText.Length > 0 && char.IsDigit(pText[0])) parallel = int.Parse(pText[0].ToString());

            _isWorking = true;
            _cts = new CancellationTokenSource();
            GlobalProgressBar.Value = 0;
            foreach (var item in TaskQueue) { item.Status = MediaTaskStatus.Pending; item.ProgressPercent = 0; item.StatusText = "Sırada..."; }
            UpdateUiState();

            var snapshot = TaskQueue.ToList();
            Action updateProgress = () => Dispatcher.BeginInvoke(new Action(() =>
            {
                double avg = snapshot.Average(x => x.ProgressPercent);
                int done = snapshot.Count(x => x.Status == MediaTaskStatus.Completed || x.Status == MediaTaskStatus.Failed);
                GlobalProgressBar.Value = avg;
                TxtStatusSummary.Text = string.Format("İşleniyor: {0}/{1} tamamlandı (%{2:0})", done, snapshot.Count, avg);
            }));

            try
            {
                await _service.ProcessBatchAsync(snapshot, _outputDirectory, parallel, updateProgress, _cts.Token);
                int ok = snapshot.Count(x => x.Status == MediaTaskStatus.Completed);
                int fail = snapshot.Count(x => x.Status == MediaTaskStatus.Failed);
                GlobalProgressBar.Value = 100;
                TxtStatusSummary.Text = fail == 0 ? string.Format("✓ Tamamlandı! {0} dosya kaydedildi.", ok) : string.Format("Bitti: {0} başarılı, {1} hatalı.", ok, fail);
                if (ChkOpenFolderWhenDone.IsChecked == true && ok > 0 && Directory.Exists(_outputDirectory))
                    try { Process.Start(new ProcessStartInfo { FileName = _outputDirectory, UseShellExecute = true }); } catch { }
            }
            finally { _isWorking = false; if (_cts != null) _cts.Dispose(); _cts = null; UpdateUiState(); }
        }
    }
}
