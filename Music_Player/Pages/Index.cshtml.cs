using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace MusicApp.Pages
{
    public class IndexModel : PageModel
    {
        public List<Song> AllSongs { get; set; } = new List<Song>();
        public List<Album> Albums { get; set; } = new List<Album>();

        public void OnGet()
        {
            LoadIndividualSongs();
            LoadAlbums();
        }

private void LoadIndividualSongs()
{
    var musicFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "music");

    if (!Directory.Exists(musicFolder))
    {
        Directory.CreateDirectory(musicFolder);
        return;
    }

    var files = Directory.GetFiles(musicFolder, "*.mp3")
        .Concat(Directory.GetFiles(musicFolder, "*.MP3"))
        .Distinct()
        .OrderBy(f => f)
        .ToList();

    int id = 1;

    foreach (var file in files)
    {
        var fileName = Path.GetFileNameWithoutExtension(file);
        
        // Нормализираме: заместваме underscore с тире, множествени spaces с единични
        fileName = fileName.Replace('_', '-').Replace("  ", " ").Trim();
        
        var parts = fileName.Split(new string[] { " - " }, StringSplitOptions.None);

        string artist;
        string title;
        string albumName;

        if (parts.Length >= 3)
        {
            artist = parts[0].Trim();
            title = parts[1].Trim();
            albumName = string.Join(" - ", parts.Skip(2)).Trim(); // Ако има още тирета в името на албума
            
            // ДЕБЪГ: Провери в конзолата какво се случва с конкретната песен
            if (title.Contains("Public Service"))
            {
                Console.WriteLine($"DEBUG: File={fileName}, Artist={artist}, Title={title}, Album={albumName}");
            }
        }
        else if (parts.Length == 2)
        {
            artist = parts[0].Trim();
            title = parts[1].Trim();
            albumName = artist;
        }
        else
        {
            artist = "Unknown Artist";
            title = fileName;
            albumName = "Unknown Artist";
        }

        var cover = FindCover(musicFolder, fileName, artist);

        AllSongs.Add(new Song
        {
            Id = id++,
            Title = title,
            Artist = artist,
            AlbumName = albumName,
            FilePath = $"/music/{Path.GetFileName(file)}",
            CoverPath = cover,
            Type = "single"
        });
    }
}        private void LoadAlbums()
        {
            var albumsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "albums");

            if (!Directory.Exists(albumsFolder))
            {
                Directory.CreateDirectory(albumsFolder);
                return;
            }

            var albumFolders = Directory.GetDirectories(albumsFolder).OrderBy(f => f).ToList();
            int albumId = 1;
            int songId = 1000;

            foreach (var folder in albumFolders)
            {
                var albumName = Path.GetFileName(folder);
                var albumCover = FindAlbumCover(folder);

                var album = new Album
                {
                    Id = albumId++,
                    Name = albumName,
                    CoverPath = albumCover,
                    Songs = new List<Song>()
                };

                var files = Directory.GetFiles(folder, "*.mp3")
                    .Concat(Directory.GetFiles(folder, "*.MP3"))
                    .Distinct()
                    .OrderBy(f => f)
                    .ToList();

                foreach (var file in files)
                {
                    var fileName = Path.GetFileNameWithoutExtension(file);
                    var cleanName = fileName;

                    if (fileName.Contains(" - "))
                    {
                        var parts = fileName.Split(new string[] { " - " }, 2, System.StringSplitOptions.None);
                        cleanName = parts[1];
                    }

                    var song = new Song
                    {
                        Id = songId++,
                        Title = cleanName,
                        Artist = albumName,
                        AlbumName = albumName,
                        FilePath = $"/albums/{albumName}/{Path.GetFileName(file)}",
                        CoverPath = albumCover, // Всички песни от албума ползват същата снимка
                        AlbumId = album.Id,
                        Type = "album"
                    };

                    album.Songs.Add(song);
                }

                if (album.Songs.Any())
                {
                    Albums.Add(album);
                }
            }
        }

        private string FindCover(string folder, string fileName, string artist)
        {
            string[] exts = { ".jpg", ".jpeg", ".png", ".webp", ".JPG", ".PNG" };

            // 1. Специфична за песен (пълно име на файл)
            foreach (var ext in exts)
            {
                var path = Path.Combine(folder, fileName + ext);
                if (System.IO.File.Exists(path))
                    return $"/music/{fileName}{ext}";
            }

            // 2. Ако името съдържа " - The Slim Shady LP" или подобно
            // Търсим снимка с името на албума (частта след последното " - ")
            if (fileName.Contains(" - "))
            {
                var parts = fileName.Split(new string[] { " - " }, System.StringSplitOptions.None);
                if (parts.Length >= 2)
                {
                    // Последната част е името на албума (The Slim Shady LP)
                    var albumName = parts[parts.Length - 1];

                    foreach (var ext in exts)
                    {
                        var path = Path.Combine(folder, albumName + ext);
                        if (System.IO.File.Exists(path))
                            return $"/music/{albumName}{ext}";
                    }
                }
            }

            // 3. Снимка по изпълнител
            if (!string.IsNullOrEmpty(artist) && artist != "Unknown Artist")
            {
                foreach (var ext in exts)
                {
                    var path = Path.Combine(folder, artist + ext);
                    if (System.IO.File.Exists(path))
                        return $"/music/{artist}{ext}";
                }
            }

            // 4. Обща снимка
            string[] commonNames = { "cover", "folder", "album", "default" };
            foreach (var name in commonNames)
            {
                foreach (var ext in exts)
                {
                    var path = Path.Combine(folder, name + ext);
                    if (System.IO.File.Exists(path))
                        return $"/music/{name}{ext}";
                }
            }

            return null;
        }

        private string FindAlbumCover(string folder)
        {
            string[] names = { "cover", "folder", "album", "front", "Cover", "Album" };
            string[] exts = { ".jpg", ".jpeg", ".png", ".webp", ".JPG", ".PNG" };

            foreach (var name in names)
            {
                foreach (var ext in exts)
                {
                    var path = Path.Combine(folder, name + ext);
                    if (System.IO.File.Exists(path))
                    {
                        var folderName = Path.GetFileName(folder);
                        return $"/albums/{folderName}/{name}{ext}";
                    }
                }
            }

            var anyImage = Directory.GetFiles(folder)
                .Where(f => f.EndsWith(".jpg") || f.EndsWith(".jpeg") || f.EndsWith(".png") ||
                           f.EndsWith(".JPG") || f.EndsWith(".PNG"))
                .FirstOrDefault();

            if (anyImage != null)
            {
                var folderName = Path.GetFileName(folder);
                return $"/albums/{folderName}/{Path.GetFileName(anyImage)}";
            }

            return null;
        }
    }

    public class Song
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Artist { get; set; }
        public string AlbumName { get; set; } // Име на албум за групиране
        public string FilePath { get; set; }
        public string CoverPath { get; set; }
        public int AlbumId { get; set; }
        public string Type { get; set; }
    }

    public class Album
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string CoverPath { get; set; }
        public List<Song> Songs { get; set; }
    }
}