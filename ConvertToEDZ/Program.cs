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
using ConvertToEDZ.Models;
using ConvertToEDZ.Services;

[assembly: AssemblyTitle("ConvertToEDZ")]
[assembly: AssemblyDescription("Sınırsız ve Ücretsiz Yerel Toplu Dosya Dönüştürücü")]
[assembly: AssemblyProduct("ConvertToEDZ")]
[assembly: AssemblyVersion("1.2.0.0")]
[assembly: AssemblyFileVersion("1.2.0.0")]

namespace ConvertToEDZ
{
    public static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            var app = new Application();
            app.Run(new MainWindow(args));
        }
    }

    public class MainWindow : Window
    {
        public ObservableCollection<FileItem> FileQueue { get; private set; }
        private readonly DocumentConverterService _converterService = new DocumentConverterService();
        private CancellationTokenSource _cts;
        private bool _isConverting;
        private string _lastSelectedOutputFolder;

        private Button BtnAddFiles, BtnAddFolder, BtnClearList, BtnEmptyAddFiles, BtnApplyAllFormat, BtnCancel, BtnConvertAll;
        private ComboBox CmbGlobalFormat;
        private TextBlock TxtQueueCount, TxtTotalSize, TxtStatusSummary, TxtConvertBtnLabel;
        private Border EmptyStatePanel, FileListPanel, DragOverlay;
        private ItemsControl FilesItemsControl;
        private CheckBox ChkOpenFolderWhenDone, ChkOverwriteExisting;
        private ProgressBar ConversionProgressBar;

        public MainWindow(string[] startupFiles)
        {
            FileQueue = new ObservableCollection<FileItem>();

            Title = "ConvertToEDZ — Sınırsız Toplu Dosya Dönüştürücü";
            Height = 700;
            Width = 1040;
            MinHeight = 560;
            MinWidth = 860;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString("#0F172A");
            AllowDrop = true;

            LoadEmbeddedIcon();
            InitializeLayout();

            DragEnter += Window_DragEnter;
            DragLeave += Window_DragLeave;
            Drop += Window_Drop;

            if (startupFiles != null && startupFiles.Length > 0)
                AddPathsToQueue(startupFiles);

            UpdateUiState();
        }

        private void LoadEmbeddedIcon()
        {
            try
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("ConvertToEDZ.app.ico"))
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
      Margin='22'>
    <Grid.Resources>
        <BooleanToVisibilityConverter x:Key='BoolToVis'/>
        <Style x:Key='PrimaryButtonStyle' TargetType='Button'>
            <Setter Property='Background' Value='#E11D48'/>
            <Setter Property='Foreground' Value='White'/>
            <Setter Property='FontWeight' Value='SemiBold'/>
            <Setter Property='FontSize' Value='14'/>
            <Setter Property='Padding' Value='22,12'/>
            <Setter Property='BorderThickness' Value='0'/>
            <Setter Property='Cursor' Value='Hand'/>
            <Setter Property='Template'>
                <Setter.Value>
                    <ControlTemplate TargetType='Button'>
                        <Border x:Name='border' Background='{TemplateBinding Background}' CornerRadius='8' Padding='{TemplateBinding Padding}'>
                            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                        </Border>
                        <ControlTemplate.Triggers>
                            <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='border' Property='Background' Value='#F43F5E'/></Trigger>
                            <Trigger Property='IsPressed' Value='True'><Setter TargetName='border' Property='Background' Value='#BE123C'/></Trigger>
                            <Trigger Property='IsEnabled' Value='False'><Setter TargetName='border' Property='Background' Value='#334155'/><Setter Property='Foreground' Value='#64748B'/></Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>
        <Style x:Key='SecondaryButtonStyle' TargetType='Button'>
            <Setter Property='Background' Value='#1E293B'/>
            <Setter Property='Foreground' Value='#E2E8F0'/>
            <Setter Property='BorderBrush' Value='#334155'/>
            <Setter Property='BorderThickness' Value='1'/>
            <Setter Property='FontWeight' Value='Medium'/>
            <Setter Property='FontSize' Value='13'/>
            <Setter Property='Padding' Value='14,8'/>
            <Setter Property='Cursor' Value='Hand'/>
            <Setter Property='Template'>
                <Setter.Value>
                    <ControlTemplate TargetType='Button'>
                        <Border x:Name='border' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='7' Padding='{TemplateBinding Padding}'>
                            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                        </Border>
                        <ControlTemplate.Triggers>
                            <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='border' Property='Background' Value='#334155'/></Trigger>
                            <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.45'/></Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>
        <Style x:Key='IconButtonStyle' TargetType='Button'>
            <Setter Property='Background' Value='Transparent'/>
            <Setter Property='Foreground' Value='#94A3B8'/>
            <Setter Property='BorderThickness' Value='0'/>
            <Setter Property='Cursor' Value='Hand'/>
            <Setter Property='Padding' Value='8,4'/>
            <Setter Property='Template'>
                <Setter.Value>
                    <ControlTemplate TargetType='Button'>
                        <Border x:Name='border' Background='{TemplateBinding Background}' CornerRadius='6' Padding='{TemplateBinding Padding}'>
                            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                        </Border>
                        <ControlTemplate.Triggers>
                            <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='border' Property='Background' Value='#334155'/><Setter Property='Foreground' Value='#F87171'/></Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>
    </Grid.Resources>

    <Grid.RowDefinitions>
        <RowDefinition Height='Auto'/>
        <RowDefinition Height='Auto'/>
        <RowDefinition Height='*'/>
        <RowDefinition Height='Auto'/>
    </Grid.RowDefinitions>

    <Border Grid.Row='0' Background='#1E293B' CornerRadius='12' Padding='18,14' BorderBrush='#334155' BorderThickness='1' Margin='0,0,0,14'>
        <Grid>
            <Grid.ColumnDefinitions><ColumnDefinition Width='Auto'/><ColumnDefinition Width='*'/><ColumnDefinition Width='Auto'/></Grid.ColumnDefinitions>
            <StackPanel Grid.Column='0' Orientation='Horizontal' VerticalAlignment='Center'>
                <Border Background='#E11D48' CornerRadius='9' Width='42' Height='42' Margin='0,0,14,0'>
                    <TextBlock Text='EDZ' Foreground='White' FontWeight='ExtraBold' FontSize='15' HorizontalAlignment='Center' VerticalAlignment='Center'/>
                </Border>
                <StackPanel VerticalAlignment='Center'>
                    <StackPanel Orientation='Horizontal' VerticalAlignment='Center'>
                        <TextBlock Text='ConvertToEDZ' Foreground='#F8FAFC' FontSize='20' FontWeight='Bold'/>
                        <Border Background='#064E3B' CornerRadius='5' Padding='8,2' Margin='10,0,0,0' VerticalAlignment='Center'>
                            <TextBlock Text='SINIRSIZ &amp; ÜCRETSİZ LOCAL' Foreground='#34D399' FontSize='10' FontWeight='Bold'/>
                        </Border>
                    </StackPanel>
                    <TextBlock Text='PDF, PPTX, DOCX, XLSX ve görselleri tek tıkla toplu olarak istediğiniz uzantıya dönüştürün' Foreground='#94A3B8' FontSize='12' Margin='0,2,0,0'/>
                </StackPanel>
            </StackPanel>
            <StackPanel Grid.Column='2' Orientation='Horizontal' VerticalAlignment='Center'>
                <Button x:Name='BtnAddFiles' Style='{StaticResource SecondaryButtonStyle}' Margin='0,0,8,0'><TextBlock Text='＋ Dosya Ekle' FontWeight='SemiBold'/></Button>
                <Button x:Name='BtnAddFolder' Style='{StaticResource SecondaryButtonStyle}' Margin='0,0,8,0'><TextBlock Text='📁 Klasör Ekle' FontWeight='SemiBold'/></Button>
                <Button x:Name='BtnClearList' Style='{StaticResource SecondaryButtonStyle}'><TextBlock Text='🗑 Listeyi Temizle'/></Button>
            </StackPanel>
        </Grid>
    </Border>

    <Border Grid.Row='1' Background='#162032' CornerRadius='10' Padding='16,10' BorderBrush='#26354D' BorderThickness='1' Margin='0,0,0,14'>
        <Grid>
            <Grid.ColumnDefinitions><ColumnDefinition Width='Auto'/><ColumnDefinition Width='*'/><ColumnDefinition Width='Auto'/></Grid.ColumnDefinitions>
            <StackPanel Grid.Column='0' Orientation='Horizontal' VerticalAlignment='Center'>
                <TextBlock Text='Toplu Hedef Uzantı:' Foreground='#CBD5E1' FontSize='13' FontWeight='SemiBold' VerticalAlignment='Center' Margin='0,0,10,0'/>
                <ComboBox x:Name='CmbGlobalFormat' Width='170' Height='32' VerticalContentAlignment='Center' FontSize='13' FontWeight='SemiBold'>
                    <ComboBoxItem Content='PDF' IsSelected='True'/><ComboBoxItem Content='DOCX'/><ComboBoxItem Content='PPTX'/><ComboBoxItem Content='XLSX'/>
                    <ComboBoxItem Content='PNG (Sayfalar)'/><ComboBoxItem Content='JPG (Sayfalar)'/><ComboBoxItem Content='PNG'/><ComboBoxItem Content='JPG'/>
                    <ComboBoxItem Content='TXT'/><ComboBoxItem Content='RTF'/><ComboBoxItem Content='CSV'/><ComboBoxItem Content='HTML'/><ComboBoxItem Content='MP4'/>
                </ComboBox>
                <Button x:Name='BtnApplyAllFormat' Style='{StaticResource SecondaryButtonStyle}' Padding='10,5' Margin='8,0,0,0'><TextBlock Text='Tümüne Uygula' FontSize='12'/></Button>
            </StackPanel>
            <StackPanel Grid.Column='2' Orientation='Horizontal' VerticalAlignment='Center'>
                <Border Background='#1E293B' BorderBrush='#334155' BorderThickness='1' CornerRadius='6' Padding='10,4' Margin='0,0,8,0'>
                    <TextBlock x:Name='TxtQueueCount' Text='0 Dosya Seçildi' Foreground='#F8FAFC' FontSize='12' FontWeight='SemiBold'/>
                </Border>
                <Border Background='#1E293B' BorderBrush='#334155' BorderThickness='1' CornerRadius='6' Padding='10,4'>
                    <TextBlock x:Name='TxtTotalSize' Text='Toplam: 0.0 KB' Foreground='#94A3B8' FontSize='12'/>
                </Border>
            </StackPanel>
        </Grid>
    </Border>

    <Grid Grid.Row='2'>
        <Border x:Name='EmptyStatePanel' Background='#131C2E' BorderBrush='#334155' BorderThickness='2' CornerRadius='14' Cursor='Hand'>
            <StackPanel HorizontalAlignment='Center' VerticalAlignment='Center' MaxWidth='600'>
                <Border Background='#1E293B' Width='76' Height='76' CornerRadius='38' HorizontalAlignment='Center' Margin='0,0,0,16' BorderBrush='#E11D48' BorderThickness='2'>
                    <TextBlock Text='📄' FontSize='34' HorizontalAlignment='Center' VerticalAlignment='Center'/>
                </Border>
                <TextBlock Text='Dosyalarınızı Buraya Sürükleyip Bırakın' Foreground='#F8FAFC' FontSize='20' FontWeight='Bold' HorizontalAlignment='Center'/>
                <TextBlock Text='10, 50 veya 100+ dosyayı aynı anda atabilirsiniz — hiçbir dosya sınırı veya üyelik limiti yoktur.' Foreground='#94A3B8' FontSize='13' TextAlignment='Center' TextWrapping='Wrap' Margin='0,8,0,18'/>
                <WrapPanel HorizontalAlignment='Center' Margin='0,0,0,22'>
                    <Border Background='#3B1D1A' BorderBrush='#D24726' BorderThickness='1' CornerRadius='6' Padding='10,4' Margin='4'><TextBlock Text='PPTX / PPT ➔ PDF' Foreground='#FCA5A5' FontSize='11' FontWeight='SemiBold'/></Border>
                    <Border Background='#172554' BorderBrush='#2B579A' BorderThickness='1' CornerRadius='6' Padding='10,4' Margin='4'><TextBlock Text='DOCX / DOC ➔ PDF' Foreground='#93C5FD' FontSize='11' FontWeight='SemiBold'/></Border>
                    <Border Background='#052E16' BorderBrush='#217346' BorderThickness='1' CornerRadius='6' Padding='10,4' Margin='4'><TextBlock Text='XLSX / XLS ➔ PDF' Foreground='#86EFAC' FontSize='11' FontWeight='SemiBold'/></Border>
                    <Border Background='#2E1065' BorderBrush='#7C3AED' BorderThickness='1' CornerRadius='6' Padding='10,4' Margin='4'><TextBlock Text='PNG / JPG ➔ PDF' Foreground='#DDD6FE' FontSize='11' FontWeight='SemiBold'/></Border>
                    <Border Background='#450A0A' BorderBrush='#EF4444' BorderThickness='1' CornerRadius='6' Padding='10,4' Margin='4'><TextBlock Text='PDF ➔ WORD / PPTX / PNG / JPG' Foreground='#FECACA' FontSize='11' FontWeight='SemiBold'/></Border>
                </WrapPanel>
                <Button x:Name='BtnEmptyAddFiles' Style='{StaticResource PrimaryButtonStyle}' HorizontalAlignment='Center' Padding='26,12'>
                    <TextBlock Text='＋ Bilgisayardan Dosya Seç (Çoklu Seçim)' FontSize='14'/>
                </Button>
            </StackPanel>
        </Border>

        <Border x:Name='FileListPanel' Visibility='Collapsed' Background='#131C2E' BorderBrush='#26354D' BorderThickness='1' CornerRadius='12' Padding='8'>
            <Grid>
                <Grid.RowDefinitions><RowDefinition Height='Auto'/><RowDefinition Height='*'/></Grid.RowDefinitions>
                <Grid Grid.Row='0' Margin='14,6,22,8'>
                    <Grid.ColumnDefinitions><ColumnDefinition Width='42'/><ColumnDefinition Width='68'/><ColumnDefinition Width='*'/><ColumnDefinition Width='95'/><ColumnDefinition Width='170'/><ColumnDefinition Width='170'/><ColumnDefinition Width='90'/></Grid.ColumnDefinitions>
                    <TextBlock Grid.Column='0' Text='#' Foreground='#64748B' FontSize='11' FontWeight='Bold'/>
                    <TextBlock Grid.Column='1' Text='TÜR' Foreground='#64748B' FontSize='11' FontWeight='Bold'/>
                    <TextBlock Grid.Column='2' Text='DOSYA ADI' Foreground='#64748B' FontSize='11' FontWeight='Bold'/>
                    <TextBlock Grid.Column='3' Text='BOYUT' Foreground='#64748B' FontSize='11' FontWeight='Bold'/>
                    <TextBlock Grid.Column='4' Text='HEDEF UZANTI' Foreground='#64748B' FontSize='11' FontWeight='Bold'/>
                    <TextBlock Grid.Column='5' Text='DURUM' Foreground='#64748B' FontSize='11' FontWeight='Bold'/>
                    <TextBlock Grid.Column='6' Text='İŞLEM' Foreground='#64748B' FontSize='11' FontWeight='Bold' HorizontalAlignment='Right'/>
                </Grid>
                <ScrollViewer Grid.Row='1' VerticalScrollBarVisibility='Auto'>
                    <ItemsControl x:Name='FilesItemsControl'>
                        <ItemsControl.ItemTemplate>
                            <DataTemplate>
                                <Border Background='#1E293B' BorderBrush='#334155' BorderThickness='1' CornerRadius='8' Padding='12,9' Margin='4,3'>
                                    <Grid VerticalAlignment='Center'>
                                        <Grid.ColumnDefinitions><ColumnDefinition Width='42'/><ColumnDefinition Width='68'/><ColumnDefinition Width='*'/><ColumnDefinition Width='95'/><ColumnDefinition Width='170'/><ColumnDefinition Width='170'/><ColumnDefinition Width='90'/></Grid.ColumnDefinitions>
                                        <TextBlock Grid.Column='0' Text='{Binding Index, StringFormat=#{0}}' Foreground='#64748B' FontSize='12' FontWeight='SemiBold' VerticalAlignment='Center'/>
                                        <Border Grid.Column='1' Background='{Binding BadgeBgColor}' CornerRadius='5' Padding='7,3' HorizontalAlignment='Left' VerticalAlignment='Center'><TextBlock Text='{Binding SourceExtension}' Foreground='White' FontSize='11' FontWeight='Bold'/></Border>
                                        <StackPanel Grid.Column='2' VerticalAlignment='Center' Margin='0,0,12,0' ToolTip='{Binding FilePath}'>
                                            <TextBlock Text='{Binding FileName}' Foreground='#F8FAFC' FontSize='13' FontWeight='Medium' TextTrimming='CharacterEllipsis'/>
                                            <TextBlock Text='{Binding FilePath}' Foreground='#64748B' FontSize='10' TextTrimming='CharacterEllipsis'/>
                                        </StackPanel>
                                        <TextBlock Grid.Column='3' Text='{Binding FileSizeFormatted}' Foreground='#94A3B8' FontSize='12' VerticalAlignment='Center'/>
                                        <StackPanel Grid.Column='4' Orientation='Horizontal' VerticalAlignment='Center'>
                                            <TextBlock Text='➔' Foreground='#E11D48' FontWeight='Bold' VerticalAlignment='Center' Margin='0,0,8,0'/>
                                            <ComboBox ItemsSource='{Binding AvailableTargetFormats}' SelectedItem='{Binding TargetExtension, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}' Width='128' Height='27' FontSize='12' FontWeight='SemiBold' VerticalContentAlignment='Center'/>
                                        </StackPanel>
                                        <Border Grid.Column='5' Background='{Binding StatusBgColor}' CornerRadius='6' Padding='10,4' HorizontalAlignment='Left' VerticalAlignment='Center' ToolTip='{Binding StatusText}'>
                                            <TextBlock Text='{Binding StatusText}' Foreground='{Binding StatusFgColor}' FontSize='11' FontWeight='SemiBold' TextTrimming='CharacterEllipsis' MaxWidth='145'/>
                                        </Border>
                                        <StackPanel Grid.Column='6' Orientation='Horizontal' HorizontalAlignment='Right' VerticalAlignment='Center'>
                                            <Button Name='BtnOpenOutputItem' Style='{StaticResource SecondaryButtonStyle}' Padding='8,3' Margin='0,0,4,0' Tag='{Binding}' Visibility='{Binding CanOpenOutput, Converter={StaticResource BoolToVis}}'><TextBlock Text='Aç' FontSize='11' Foreground='#34D399' FontWeight='Bold'/></Button>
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
                <TextBlock Text='📥' FontSize='48' HorizontalAlignment='Center'/>
                <TextBlock Text='Dosyaları Listeye Eklemek İçin Bırakın' Foreground='White' FontSize='22' FontWeight='Bold' Margin='0,10,0,0'/>
            </StackPanel>
        </Border>
    </Grid>

    <Border Grid.Row='3' Background='#1E293B' CornerRadius='12' Padding='18,14' BorderBrush='#334155' BorderThickness='1' Margin='0,14,0,0'>
        <Grid>
            <Grid.ColumnDefinitions><ColumnDefinition Width='*'/><ColumnDefinition Width='Auto'/></Grid.ColumnDefinitions>
            <StackPanel Grid.Column='0' VerticalAlignment='Center' Margin='0,0,20,0'>
                <WrapPanel Orientation='Horizontal' Margin='0,0,0,8'>
                    <CheckBox x:Name='ChkOpenFolderWhenDone' Content='İşlem bitince kaydedilen klasörü aç' IsChecked='True' Foreground='#E2E8F0' FontSize='12' Margin='0,0,20,0' VerticalContentAlignment='Center'/>
                    <CheckBox x:Name='ChkOverwriteExisting' Content='Aynı isimli dosya varsa üzerine yaz (işaretlenmezse numara ekler)' IsChecked='False' Foreground='#94A3B8' FontSize='12' VerticalContentAlignment='Center'/>
                </WrapPanel>
                <Grid>
                    <Grid.ColumnDefinitions><ColumnDefinition Width='260'/><ColumnDefinition Width='*'/></Grid.ColumnDefinitions>
                    <ProgressBar x:Name='ConversionProgressBar' Grid.Column='0' Height='10' Minimum='0' Maximum='100' Value='0' Background='#0F172A' Foreground='#E11D48' BorderThickness='0' VerticalAlignment='Center'/>
                    <TextBlock x:Name='TxtStatusSummary' Grid.Column='1' Text='Hazır — Dosyalarınızı ekleyip Dönüştür ve Kaydet butonuna tıklayın.' Foreground='#94A3B8' FontSize='12' VerticalAlignment='Center' Margin='12,0,0,0' TextTrimming='CharacterEllipsis'/>
                </Grid>
            </StackPanel>
            <StackPanel Grid.Column='1' Orientation='Horizontal' VerticalAlignment='Center'>
                <Button x:Name='BtnCancel' Style='{StaticResource SecondaryButtonStyle}' Visibility='Collapsed' Margin='0,0,10,0' Padding='16,12'><TextBlock Text='⏹ İptal Et' Foreground='#F87171' FontWeight='SemiBold'/></Button>
                <Button x:Name='BtnConvertAll' Style='{StaticResource PrimaryButtonStyle}' IsEnabled='False'><TextBlock x:Name='TxtConvertBtnLabel' Text='🚀 DÖNÜŞTÜR VE KAYDET (KLASÖR SEÇ)'/></Button>
            </StackPanel>
        </Grid>
    </Border>
</Grid>";

            var root = (Grid)XamlReader.Parse(xaml);
            Content = root;

            BtnAddFiles = (Button)root.FindName("BtnAddFiles");
            BtnAddFolder = (Button)root.FindName("BtnAddFolder");
            BtnClearList = (Button)root.FindName("BtnClearList");
            BtnEmptyAddFiles = (Button)root.FindName("BtnEmptyAddFiles");
            CmbGlobalFormat = (ComboBox)root.FindName("CmbGlobalFormat");
            BtnApplyAllFormat = (Button)root.FindName("BtnApplyAllFormat");
            TxtQueueCount = (TextBlock)root.FindName("TxtQueueCount");
            TxtTotalSize = (TextBlock)root.FindName("TxtTotalSize");
            EmptyStatePanel = (Border)root.FindName("EmptyStatePanel");
            FileListPanel = (Border)root.FindName("FileListPanel");
            FilesItemsControl = (ItemsControl)root.FindName("FilesItemsControl");
            DragOverlay = (Border)root.FindName("DragOverlay");
            ChkOpenFolderWhenDone = (CheckBox)root.FindName("ChkOpenFolderWhenDone");
            ChkOverwriteExisting = (CheckBox)root.FindName("ChkOverwriteExisting");
            ConversionProgressBar = (ProgressBar)root.FindName("ConversionProgressBar");
            TxtStatusSummary = (TextBlock)root.FindName("TxtStatusSummary");
            BtnCancel = (Button)root.FindName("BtnCancel");
            BtnConvertAll = (Button)root.FindName("BtnConvertAll");
            TxtConvertBtnLabel = (TextBlock)root.FindName("TxtConvertBtnLabel");

            FilesItemsControl.ItemsSource = FileQueue;
            FilesItemsControl.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnItemButtonClick));

            BtnAddFiles.Click += BtnAddFiles_Click;
            BtnEmptyAddFiles.Click += BtnAddFiles_Click;
            BtnAddFolder.Click += BtnAddFolder_Click;
            BtnClearList.Click += BtnClearList_Click;
            EmptyStatePanel.MouseLeftButtonUp += (s, e) => BtnAddFiles_Click(s, e);
            CmbGlobalFormat.SelectionChanged += (s, e) => ApplyGlobalFormatToQueue();
            BtnApplyAllFormat.Click += (s, e) => ApplyGlobalFormatToQueue();
            BtnConvertAll.Click += BtnConvertAll_Click;
            BtnCancel.Click += (s, e) => { if (_cts != null && !_cts.IsCancellationRequested) _cts.Cancel(); };
        }

        private void OnItemButtonClick(object sender, RoutedEventArgs e)
        {
            var btn = e.OriginalSource as Button;
            if (btn == null) return;
            var item = btn.Tag as FileItem;
            if (item == null) return;

            if (btn.Name == "BtnRemoveItem")
            {
                if (_isConverting) return;
                FileQueue.Remove(item);
                for (int i = 0; i < FileQueue.Count; i++) FileQueue[i].Index = i + 1;
                UpdateUiState();
            }
            else if (btn.Name == "BtnOpenOutputItem" && !string.IsNullOrEmpty(item.OutputPath))
            {
                try { Process.Start(new ProcessStartInfo { FileName = item.OutputPath, UseShellExecute = true }); } catch { }
            }
        }

        private string GetSelectedGlobalFormat()
        {
            var cbi = CmbGlobalFormat != null ? CmbGlobalFormat.SelectedItem as ComboBoxItem : null;
            return (cbi != null && cbi.Content != null) ? cbi.Content.ToString() : "PDF";
        }

        private void AddPathsToQueue(IEnumerable<string> paths)
        {
            string globalFormat = GetSelectedGlobalFormat();
            int added = 0;
            foreach (var raw in paths)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                if (Directory.Exists(raw))
                {
                    try
                    {
                        foreach (var f in Directory.EnumerateFiles(raw, "*.*", SearchOption.AllDirectories).Where(FileItem.IsSupportedFile))
                            if (TryAddSingleFile(f, globalFormat)) added++;
                    }
                    catch { }
                }
                else if (File.Exists(raw) && FileItem.IsSupportedFile(raw))
                {
                    if (TryAddSingleFile(raw, globalFormat)) added++;
                }
            }
            if (added > 0)
            {
                for (int i = 0; i < FileQueue.Count; i++) FileQueue[i].Index = i + 1;
                UpdateUiState();
                TxtStatusSummary.Text = string.Format("{0} yeni dosya eklendi. Toplam {1} dosya hazır.", added, FileQueue.Count);
            }
        }

        private bool TryAddSingleFile(string filePath, string preferredTarget)
        {
            string full = Path.GetFullPath(filePath);
            if (FileQueue.Any(f => string.Equals(f.FilePath, full, StringComparison.OrdinalIgnoreCase))) return false;
            var item = new FileItem(full, FileQueue.Count + 1);
            if (item.AvailableTargetFormats.Contains(preferredTarget)) item.TargetExtension = preferredTarget;
            FileQueue.Add(item);
            return true;
        }

        private void UpdateUiState()
        {
            if (EmptyStatePanel == null) return;
            bool hasFiles = FileQueue.Count > 0;
            EmptyStatePanel.Visibility = hasFiles ? Visibility.Collapsed : Visibility.Visible;
            FileListPanel.Visibility = hasFiles ? Visibility.Visible : Visibility.Collapsed;
            TxtQueueCount.Text = string.Format("{0} Dosya Seçildi", FileQueue.Count);
            TxtTotalSize.Text = "Toplam: " + FileItem.FormatBytes(FileQueue.Sum(f => f.FileSizeBytes));
            BtnConvertAll.IsEnabled = hasFiles && !_isConverting;
            BtnAddFiles.IsEnabled = !_isConverting;
            BtnAddFolder.IsEnabled = !_isConverting;
            BtnClearList.IsEnabled = hasFiles && !_isConverting;
            BtnCancel.Visibility = _isConverting ? Visibility.Visible : Visibility.Collapsed;
            if (!_isConverting)
                TxtConvertBtnLabel.Text = hasFiles ? string.Format("🚀 {0} DOSYAYI DÖNÜŞTÜR VE KAYDET", FileQueue.Count) : "🚀 DÖNÜŞTÜR VE KAYDET (KLASÖR SEÇ)";
        }

        private void BtnAddFiles_Click(object sender, RoutedEventArgs e)
        {
            if (_isConverting) return;
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Dönüştürülecek Dosyaları Seçin",
                Multiselect = true,
                Filter = "Desteklenen Tüm Dosyalar|*.pdf;*.pptx;*.ppt;*.ppsx;*.pps;*.odp;*.potx;*.docx;*.doc;*.rtf;*.txt;*.odt;*.html;*.htm;*.xlsx;*.xls;*.xlsm;*.csv;*.ods;*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tiff;*.tif|Tüm Dosyalar|*.*"
            };
            if (dlg.ShowDialog(this) == true && dlg.FileNames.Length > 0) AddPathsToQueue(dlg.FileNames);
        }

        private void BtnAddFolder_Click(object sender, RoutedEventArgs e)
        {
            if (_isConverting) return;
            using (var dlg = new System.Windows.Forms.FolderBrowserDialog())
            {
                dlg.Description = "İçindeki dosyaların ekleneceği klasörü seçin:";
                dlg.ShowNewFolderButton = false;
                if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.SelectedPath))
                    AddPathsToQueue(new[] { dlg.SelectedPath });
            }
        }

        private void BtnClearList_Click(object sender, RoutedEventArgs e)
        {
            if (_isConverting) return;
            FileQueue.Clear();
            ConversionProgressBar.Value = 0;
            TxtStatusSummary.Text = "Liste temizlendi.";
            UpdateUiState();
        }

        private void ApplyGlobalFormatToQueue()
        {
            if (FileQueue == null || FileQueue.Count == 0) return;
            string target = GetSelectedGlobalFormat();
            foreach (var item in FileQueue)
                if (item.AvailableTargetFormats.Contains(target)) item.TargetExtension = target;
        }

        private void Window_DragEnter(object sender, DragEventArgs e)
        {
            if (_isConverting) return;
            if (e.Data.GetDataPresent(DataFormats.FileDrop)) { e.Effects = DragDropEffects.Copy; DragOverlay.Visibility = Visibility.Visible; }
            else e.Effects = DragDropEffects.None;
            e.Handled = true;
        }

        private void Window_DragLeave(object sender, DragEventArgs e) { DragOverlay.Visibility = Visibility.Collapsed; e.Handled = true; }

        private void Window_Drop(object sender, DragEventArgs e)
        {
            DragOverlay.Visibility = Visibility.Collapsed;
            if (_isConverting) return;
            var dropped = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (dropped != null && dropped.Length > 0) AddPathsToQueue(dropped);
            e.Handled = true;
        }

        private async void BtnConvertAll_Click(object sender, RoutedEventArgs e)
        {
            if (_isConverting || FileQueue.Count == 0) return;
            string defaultDir = _lastSelectedOutputFolder ?? Path.GetDirectoryName(FileQueue[0].FilePath) ?? Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            string outputDirectory;
            using (var dlg = new System.Windows.Forms.FolderBrowserDialog())
            {
                dlg.Description = string.Format("Dönüştürülecek {0} dosyanın kaydedileceği klasörü seçin:", FileQueue.Count);
                dlg.SelectedPath = defaultDir;
                dlg.ShowNewFolderButton = true;
                if (dlg.ShowDialog() != System.Windows.Forms.DialogResult.OK || string.IsNullOrWhiteSpace(dlg.SelectedPath)) return;
                outputDirectory = dlg.SelectedPath;
            }
            _lastSelectedOutputFolder = outputDirectory;

            bool overwrite = ChkOverwriteExisting.IsChecked == true;
            bool openWhenDone = ChkOpenFolderWhenDone.IsChecked == true;

            _isConverting = true;
            _cts = new CancellationTokenSource();
            ConversionProgressBar.Value = 0;
            foreach (var item in FileQueue) { item.Status = ConversionStatus.Pending; item.StatusText = "Sırada..."; }
            UpdateUiState();

            var snapshot = FileQueue.ToList();
            var progress = new Progress<ConversionProgressReport>(r =>
            {
                double pct = r.Total > 0 ? (r.Current * 100.0 / r.Total) : 0;
                ConversionProgressBar.Value = pct;
                TxtStatusSummary.Text = string.Format("[{0}/{1}] ({2:0}%) — {3}", r.Current, r.Total, pct, r.Item.FileName);
            });

            try
            {
                await _converterService.ConvertBatchAsync(snapshot, outputDirectory, overwrite, progress, _cts.Token);
                int ok = FileQueue.Count(x => x.Status == ConversionStatus.Completed);
                int fail = FileQueue.Count(x => x.Status == ConversionStatus.Failed);
                ConversionProgressBar.Value = 100;
                TxtStatusSummary.Text = fail == 0
                    ? string.Format("✓ Tamamlandı! {0}/{1} dosya kaydedildi.", ok, FileQueue.Count)
                    : string.Format("Bitti: {0} başarılı, {1} hatalı.", ok, fail);

                if (openWhenDone && ok > 0 && Directory.Exists(outputDirectory))
                    try { Process.Start(new ProcessStartInfo { FileName = outputDirectory, UseShellExecute = true }); } catch { }
            }
            finally
            {
                _isConverting = false;
                if (_cts != null) _cts.Dispose();
                _cts = null;
                UpdateUiState();
            }
        }
    }
}
