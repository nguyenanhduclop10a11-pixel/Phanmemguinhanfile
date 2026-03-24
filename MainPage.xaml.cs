using FileTransferApp.Models;
using Microsoft.Maui.Controls;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;



namespace FileTransferApp
{
    public partial class MainPage : ContentPage
    {
        string baseUrl = DeviceInfo.Platform == DevicePlatform.Android
    ? "http://10.0.2.2:5263"   
    : "http://localhost:5263"; 
        string? selectedFile;

        public MainPage()
        {
            InitializeComponent();
            _ = LoadFiles();
        }

        private async void OnPickFile(object sender, EventArgs e)
        {
            var result = await FilePicker.PickAsync();

            if (result != null)
            {
                selectedFile = result.FullPath;
                txtFilePath.Text = selectedFile;
            }
        }

        private async void OnUpload(object sender, EventArgs e)
        {
            try
            {
                var file = await FilePicker.PickAsync();

                if (file == null)
                {
                    await DisplayAlert("Lỗi", "Chưa chọn file", "OK");
                    return;
                }

                var filePath = file.FullPath;

                var client = new HttpClient();

                var content = new MultipartFormDataContent();

                var stream = File.OpenRead(filePath);
                var fileContent = new StreamContent(stream);

                fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/octet-stream");

                content.Add(fileContent, "File", Path.GetFileName(filePath));

                var response = await client.PostAsync($"{baseUrl}/api/File/upload", content);

                var result = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    await DisplayAlert("OK", "Upload thành công", "OK");
                    await LoadFiles();
                }
                else
                {
                    await DisplayAlert("Lỗi", result, "OK");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Lỗi", ex.Message, "OK");
            }
        }
        private async void OnDelete(object sender, EventArgs e)
        {
            var button = sender as Button;

            if (button?.CommandParameter == null)
            {
                await DisplayAlert("Lỗi", "ID bị null", "OK");
                return;
            }

            int id = int.Parse(button.CommandParameter.ToString());

            var url = $"{baseUrl}/api/File/{id}";

            Console.WriteLine(url);

            var client = new HttpClient(); // ✅ THÊM DÒNG NÀY

            var response = await client.DeleteAsync(url);

            if (response.IsSuccessStatusCode)
            {
                await DisplayAlert("OK", "Đã xóa", "OK");
                await LoadFiles();
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                await DisplayAlert("Lỗi", error, "OK");
            }
        }
        private async void OnDownload(object sender, EventArgs e)
        {
            var button = sender as Button;
            var file = button.BindingContext as FileModel;

            if (file == null)
            {
                await DisplayAlert("Lỗi", "File null", "OK");
                return;
            }

            try
            {
                var client = new HttpClient();

                var url = $"{baseUrl}/api/file/download?id={file.Id}";
                var data = await client.GetByteArrayAsync(url);

                var fileName = file.FileName ?? "downloaded_file";
                var path = Path.Combine(FileSystem.AppDataDirectory, fileName);

                File.WriteAllBytes(path, data);

                await DisplayAlert("OK", $"Đã tải về: {path}", "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Lỗi", ex.Message, "OK");
            }
        }

        private async Task LoadFiles()
        {
            try
            {
                var client = new HttpClient();

                var json = await client.GetStringAsync($"{baseUrl}/api/file");

                var files = System.Text.Json.JsonSerializer.Deserialize<List<FileModel>>(json);

                fileList.ItemsSource = files;
            }
            catch (Exception ex)
            {
                await DisplayAlert("Lỗi", ex.Message, "OK");
            }
        }
        private async void OnSearch(object sender, TextChangedEventArgs e)
        {
            var keyword = e.NewTextValue ?? "";

            if (string.IsNullOrWhiteSpace(keyword))
                return; 

            var client = new HttpClient();

            var keywordEncoded = Uri.EscapeDataString(keyword);
            var url = $"{baseUrl}/api/file/search?keyword={keywordEncoded}";
            var json = await client.GetStringAsync(url);

            var files = System.Text.Json.JsonSerializer
                .Deserialize<List<FileModel>>(json) ?? new List<FileModel>();

            fileList.ItemsSource = files;
        }
    }
}
