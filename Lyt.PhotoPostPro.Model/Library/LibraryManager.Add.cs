namespace Lyt.PhotoPostPro.Model.Library;

// To avoid namespace conflicts for 'Path' 
using System.IO;

public sealed partial class LibraryManager
{
    public bool IsAlreadyInLibrary(Metadata metadata, out Metadata? existingMetadata)
    {
        existingMetadata = null;

        try
        {
            // Check if the target library folder is existing 
            MetadataFolders metadataFolders = new(metadata);
            string targetFolder = metadataFolders.WouldBeDirectoryPath(this.libraryFolderPath);
            if (!Directory.Exists(targetFolder))
            {
                return false;
            }

            string sourceFilename = Path.GetFileName(metadata.FullPath);
            string targetPath = Path.Combine(targetFolder, sourceFilename);
            if (!File.Exists(targetPath))
            {
                return false;
            }

            string filename = Path.GetFileNameWithoutExtension(targetPath);
            string metaFilename = filename + "_META.json";
            string metaPath = Path.Combine(targetFolder, metaFilename);
            string read = File.ReadAllText(metaPath);
            var jsonTypeInfo = AppJsonContext.Default.Metadata;
            existingMetadata = this.fileManager.Deserialize(read, jsonTypeInfo);

            return true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            return false;
        }
    }

    // Returns true if we can add the file to the library, false if it is a duplicate
    // No conflict
    //      - or - 
    // this file is a RAW that takes precedence over the JPG, so we can add it to the library
    public static bool CheckForDuplicates(string imageFullPath, string targetFolder)
    {
        string filename = Path.GetFileNameWithoutExtension(imageFullPath);
        var existingFiles = Directory.EnumerateFiles(targetFolder, filename, SearchOption.TopDirectoryOnly);
        if (!existingFiles.Any())
        {
            // No other files with the same name, so we can add it to the library
            return true;
        }

        foreach (string existingFile in existingFiles)
        {
            string existingExtension = Path.GetExtension(existingFile).ToLowerInvariant();
            if (ImageLoader.HasRawExtension(existingExtension))
            {
                // There is already a RAW file with the same name,
                // so we cannot add this file to the library
                return false;
            }
        }

        return true;
    }

    public bool AddDownloadedFiles(List<Metadata> files)
    {
        int errors = 0;
        List<Exception> exceptions = [];

        bool AddDownloadedFile(Metadata metadata)
        {
            try
            {
                string fullPath = metadata.FullPath;
                if (!File.Exists(fullPath))
                {
                    throw new Exception("No such file: " + fullPath);
                }

                if (this.IsAlreadyInLibrary(metadata, out Metadata? _))
                {
                    throw new Exception("Already present in library: " + fullPath);
                }

                // Create target library folder if needed 
                MetadataFolders metadataFolders = new(metadata);
                string targetFolder = metadataFolders.CreateDirectoryPathIfNeeded(this.libraryFolderPath);

                if (!CheckForDuplicates(fullPath, targetFolder))
                {
                    throw new Exception("Duplicate file found in library: " + fullPath);
                }

                // Move main file 
                string targetFilename = Path.GetFileName(fullPath);
                string targetPath = Path.Combine(targetFolder, targetFilename);
                File.Move(fullPath, targetPath, overwrite: true);

                // A few times copying the main file has failed without any exception,
                // so we check if the file is there and retry after a short delay
                if (!File.Exists(targetPath))
                {
                    if (Debugger.IsAttached) { Debugger.Break(); }

                    // Retry after a short delay
                    Task.Delay(50).Wait();
                    File.Move(fullPath, targetPath, overwrite: true);
                    if (!File.Exists(targetPath))
                    {
                        // Still not there, so we give up
                        throw new Exception("Failed to copy main image file: " + fullPath);
                    }
                }

                // Move thumbnail file 
                string? sourceFolder =
                Path.GetDirectoryName(fullPath) ??
                throw new Exception("No source folder for: " + fullPath);
                string filenameThumbnail = metadata.Filename + "_THUMB.jpg";
                string targetPathThumbnail = Path.Combine(targetFolder, filenameThumbnail);
                string sourcePathThumbnail = Path.Combine(sourceFolder, filenameThumbnail);
                File.Move(sourcePathThumbnail, targetPathThumbnail, overwrite: true);

                // Read back so that we can populate the cache
                byte[] thumbnailImageBytes = File.ReadAllBytes(targetPathThumbnail);

                return this.AddFileFinalSteps(metadata, targetPath, targetFolder, thumbnailImageBytes);
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex);
                this.logger.Warning("Exception thrown while AddDownloadedFiles: " + ex);
                lock (exceptions)
                {
                    ++errors;
                    exceptions.Add(ex);
                }

                return false;
            }
        }

#if DEBUG 
        foreach (var file in files)
        {
            AddDownloadedFile(file);
        }
#else
        Parallel.For(0, files.Count, index =>
        {
            AddDownloadedFile(files[index]);
        });

#endif

        this.CapturedFolderTree.Sort();
        this.UnratedFolderTree.Sort();

        // Notify UI 
        // Send only one message should be enough - See how the message is processed in the library view
        new FolderTreeUpdatedMessage(FolderTreeKind.Unrated).Publish();

        // TODO: Return more details 
        return errors == 0;
    }

    public void SortTrees()
    {
        this.CapturedFolderTree.Sort();
        this.UnratedFolderTree.Sort();
    }

    public bool AddDroppedFile(LoadedImage loadedImage, bool doSort = true)
    {
        try
        {
            if (!loadedImage.IsPreLoaded)
            {
                throw new Exception("Image is not preloaded.");
            }

            // ! Checked by loadedImage.IsPreLoaded
            Metadata metadata = loadedImage.Metadata!;
            string fullPath = metadata.FullPath;

            if (this.IsAlreadyInLibrary(metadata, out Metadata? _))
            {
                throw new Exception("Already present in library: " + fullPath);
            }

            // ! Checked by loadedImage.IsPreLoaded
            byte[] thumbnailImageBytes = loadedImage.JpgThumbnail!;
            if (!File.Exists(fullPath))
            {
                throw new Exception("No such file: " + fullPath);
            }

            // Create target folder if needed 
            MetadataFolders metadataFolders = new(metadata);
            string targetFolder = metadataFolders.CreateDirectoryPathIfNeeded(this.libraryFolderPath);

            if (!CheckForDuplicates(fullPath, targetFolder))
            {
                throw new Exception("Duplicate file found in library: " + fullPath);
            }

            // Copy main file - NOT Move 
            string targetFilename = Path.GetFileName(fullPath);
            string targetPath = Path.Combine(targetFolder, targetFilename);
            File.Copy(fullPath, targetPath, overwrite: true);

            // Update metadata to reflect the new location of the main file
            metadata.HasMovedTo(targetPath);

            // Create thumbnail file 
            string filenameThumbnail = metadata.Filename + "_THUMB.jpg";
            string targetPathThumbnail = Path.Combine(targetFolder, filenameThumbnail);
            File.WriteAllBytes(targetPathThumbnail, thumbnailImageBytes);

            bool success = this.AddFileFinalSteps(metadata, targetPath, targetFolder, thumbnailImageBytes);
            if (success && doSort)
            {
                this.CapturedFolderTree.Sort();
                this.UnratedFolderTree.Sort();
            }

            return success;
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            this.logger.Warning("Exception thrown while AddDroppedFile: " + ex);
            return false;
        }
    }


    private bool AddFileFinalSteps(
        Metadata metadata, string imageFilePath, string imageFileFolder, byte[] thumbnailImageBytes)
    {
        try
        {
            // Verify main image file 
            FileInfo fileInfo = new(imageFilePath);
            if (!fileInfo.Exists)
            {
                throw new Exception("Failed to copy file" + metadata.FullPath);
            }

            if (fileInfo.Length != metadata.Length)
            {
                throw new Exception("Failed to verify file copy" + metadata.FullPath);
            }

            // update metadata 
            metadata.HasMovedTo(imageFilePath);
            metadata.AddedToLibraryUTC = DateTime.UtcNow;

            // Finally serialize and save metadata 
            string filenameMetadata = metadata.Filename + "_META.json";
            string targetPathMetadata = Path.Combine(imageFileFolder, filenameMetadata);
            var jsonTypeInfo = AppJsonContext.Default.Metadata;
            string serialized = this.fileManager.Serialize(metadata, jsonTypeInfo);
            File.WriteAllText(targetPathMetadata, serialized);

            // Now update in memory data structures 
            // There can be multiple threads moving files so we need to lock them
            lock (this.lockObject)
            {
                // Add thumbnail to cache 
                LoadedThumbnail loadedThumbnail = new(metadata, thumbnailImageBytes);

                // Prevents trouble if we already have it, usually because of some previous aborted process
                this.LoadedThumbnails.TryAdd(targetPathMetadata, loadedThumbnail);

                // Update folder trees 
                _ = this.CapturedFolderTree.UpdateOnFileAdded(DateKind.Captured, metadata, targetPathMetadata, doSort: false);
                _ = this.UnratedFolderTree.UpdateOnFileAdded(DateKind.Added, metadata, targetPathMetadata, doSort: false);
            }

            // All good 
            return true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            this.logger.Warning("Exception thrown while AddFileFinalSteps: " + ex);
            return false;
        }
    }

    public void UpdateEditedFile(Metadata metadata)
    {
        // Check if library manager is initialized
        if ((this.fileManager is null) || (this.EditedFolderTree is null))
        {
            throw new Exception("Library Manager is not initialized.");
        }

        try
        {
            // Update folder tree 
            string metadataFilePath = metadata.MetadataFullPath();
            this.EditedFolderTree.Remove(metadataFilePath);
            var dayFolder = this.EditedFolderTree.UpdateOnFileAdded(DateKind.Edited, metadata, metadataFilePath);

            // Notify UI, if needed
            if (dayFolder is not null)
            {
                new FolderTreeUpdatedMessage(FolderTreeKind.Edited, dayFolder).Publish();
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            this.logger.Warning("Exception thrown while UpdateEditedFile: " + ex);
        }
    }

    public HashSet<string> FindFilesUnratedOrEdited(
        DayFolder? selectedDay, MonthFolder? selectedMonth, YearFolder selectedYear,
        bool forUnrated, out int zeroStarCount)
    {
        zeroStarCount = 0;
        List<string> list = new(this.LoadedThumbnails.Count);

        bool checkDay = selectedDay is not null;
        // ! Checked by check day 
        int sDay = checkDay ? selectedDay!.Day : -1;

        bool checkMonth = selectedMonth is not null;
        // ! Checked by check month
        int sMonth = checkMonth ? selectedMonth!.Month : -1;
        int sYear = selectedYear.Year;

        List<LoadedThumbnail> loadedThumbnailsList = new(list.Count);
        foreach (var thumbnail in this.LoadedThumbnails)
        {
            Metadata metadata = thumbnail.Value.Metadata;
            DateTime date =
                forUnrated ?
                    metadata.AddedToLibraryUTC.ToLocalTime().Date :
                    metadata.LastEditedUTC.ToLocalTime().Date;
            if (date.Year != sYear)
            {
                continue;
            }

            if (checkMonth && date.Month != sMonth)
            {
                continue;
            }

            if (checkDay && date.Day != sDay)
            {
                continue;
            }

            if (forUnrated && metadata.Rating > 0)
            {
                continue;
            }

            if (metadata.Rating == 0)
            {
                ++zeroStarCount;
            }

            loadedThumbnailsList.Add(thumbnail.Value);
        }

        return [.. (from thumb in loadedThumbnailsList
                orderby thumb.Metadata.Captured ascending
                select thumb.Metadata.MetadataFullPath())];
    }

    public void GenerateFolderTree()
    {
        try
        {
            // On first run we need to wait until the folders have been successfully created 
            bool noLibraryFolderPath = true;
            int retries = 5;
            while (retries > 0 && noLibraryFolderPath)
            {
                if (Directory.Exists(this.libraryFolderPath))
                {
                    noLibraryFolderPath = false;
                    break;
                }

                Task.Delay(100).Wait();
                --retries;
            }

            if (noLibraryFolderPath)
            {
                throw new Exception("No Library Folder Path");
            }
            else
            {
                var folderTree = FolderTree.GenerateFromFilesOnDisk(this.libraryFolderPath);
                this.CapturedFolderTree = folderTree;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            this.logger.Error("GenerateFolderTree Exception: \n" + ex.ToString());
            if (Debugger.IsAttached) { Debugger.Break(); }
        }
    }

    public void LoadHdImages(List<Metadata> metadataList)
    {
        Parallel.For(0, metadataList.Count, index =>
        {
            Metadata metadata = metadataList[index];
            string path = metadata.MetadataFullPath();
            if (this.LoadedHdImages.ContainsKey(path))
            {
                return;
            }

            if (0 == index % 2)
            {
                // throttle 
                Task.Delay(40).Wait();
            }

            LoadedImage? loadedHdImage = ImageLoader.LoadHdImage(metadata);
            if (loadedHdImage is not null)
            {
                if (loadedHdImage.JpgThumbnail is byte[] imageBytes && loadedHdImage.Metadata is not null)
                {
                    lock (this.LoadedHdImages)
                    {
                        this.LoadedHdImages.Add(path, loadedHdImage);
                    }
                }

                // throttle 
                Task.Delay(40).Wait();
            }
        });
    }
}