using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Dynamic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.ComTypes;
using System.Threading.Tasks;
using System.Windows.Media;
using DevExpress.Mvvm;
using DevExpress.Mvvm.CodeGenerators;
using DevExpress.Mvvm.Native;
using FileExplorer.Core;
using FileExplorer.Helpers;
using FileExplorer.Messages;
using FileExplorer.Persistence;
using FileExplorer.Properties;
using MahApps.Metro.IconPacks;
using MimeTypes;
using TagLib;
using Vanara.Extensions;
using Vanara.Windows.Shell;
using static Vanara.PInvoke.Ole32;

namespace FileExplorer.Model
{
    [GenerateViewModel(ImplementIDataErrorInfo = true)]
    public partial class FileModel : IEditableObject
    {
        #region Fields

        [GenerateProperty]
        private long size;

        [GenerateProperty]
        private long freeSpace;

        [GenerateProperty]
        private long largestFileSize;

        [GenerateProperty]
        [Required(ErrorMessageResourceName = "InvalidFileNameMessage", ErrorMessageResourceType = typeof(Properties.Resources))]
        [RegularExpression(@"^[^\/<>*?:""|\\]*$", ErrorMessageResourceName = "InvalidFileNameMessage", ErrorMessageResourceType = typeof(Properties.Resources))]
        private string name;

        [GenerateProperty]
        private string fullName;

        [GenerateProperty]
        private string fullPath;

        [GenerateProperty]
        private string parentName;

        [GenerateProperty]
        private string parentPath;

        [GenerateProperty]
        private string extension;

        [GenerateProperty]
        private string mimeType;

        [GenerateProperty]
        private string description;

        [GenerateProperty]
        private string linkPath;

		[GenerateProperty]
        private DateTime dateCreated;

        [GenerateProperty]
        private DateTime dateModified;

        [GenerateProperty]
        private DateTime dateAccessed;

        [GenerateProperty]
        private object tag;

        [GenerateProperty]
        private FileModel parent;

        [GenerateProperty]
        private bool isImage;

        [GenerateProperty]
        private bool isVideo;

        [GenerateProperty]
        private bool isAudio;

        [GenerateProperty]
        private FileModelCollectionView content;

        [GenerateProperty]
        private FileModelCollectionView folders;

        [GenerateProperty]
        private DateTime dateDeleted;

        [GenerateProperty]
        private string originalPath;

        [GenerateProperty]
        private string originalLocation;

        [GenerateProperty]
        private bool isRecycleBin;

        protected FileModelCollection Children
        {
            get => children;
            set
            {
                children = value;
                if (children != null)
                {
                    Content = new FileModelCollectionView(children);
                    Folders = new FileModelCollectionView(children, x => x.IsDirectory);
                }
            }
        }
        private FileModelCollection children;

        #endregion

        #region Properties

		public bool IsDirectory { get; private set; }

        public bool IsDrive { get; private set; }

        public bool IsHidden { get; private set; }

        public bool IsSystem { get; private set; }

        public bool IsRoot { get; private set; }

        public bool IsLink { get; private set; }

		public bool IsLinkValid { get; private set; }

		public bool IsLinkDirectory { get; private set; }

		public bool IsMedia => IsImage || IsVideo || IsAudio;

        public bool IsPathRooted => Path.IsPathRooted(ParentPath);

		#region MediaInfo

        public dynamic MediaInfo
        {
            get
            {
                if (!SupportedMimeType)
                    return MediaProperties;

                if (mediaInfo == null)
                {
					mediaInfo = NotifyTask.Create(ReadMediaInfo);
					mediaInfo.PropertyChanged += (s, e) =>
					{
						if (e.PropertyName == nameof(NotifyTask.IsCompleted) && mediaInfo.IsCompleted)
						{
                            if (mediaInfo.Result?.Properties == null)
                            {
                                IsImage = false;
                                IsVideo = false;
                                IsAudio = false;
                            }

							if (IsImage && mediaInfo.Result.Properties.MediaTypes.HasFlag(MediaTypes.Photo))
                            {
								Width = mediaInfo.Result.Properties.PhotoWidth;
                                Height = mediaInfo.Result.Properties.PhotoHeight;
							}
							
                            if (IsVideo && mediaInfo.Result.Properties.MediaTypes.HasFlag(MediaTypes.Video))
                            {
								Width = mediaInfo.Result.Properties.VideoWidth;
								Height = mediaInfo.Result.Properties.VideoHeight;
								Duration = mediaInfo.Result.Properties.Duration;
							}

							if (IsAudio && mediaInfo.Result.Properties.MediaTypes.HasFlag(MediaTypes.Audio))
                            {
                                Duration = mediaInfo.Result.Properties.Duration;
								AudioBitrate = mediaInfo.Result.Properties.AudioBitrate;
								AudioChannels = mediaInfo.Result.Properties.AudioChannels;
								AudioSampleRate = mediaInfo.Result.Properties.AudioSampleRate;
							}

                            if (IsAudio && mediaInfo.Result.Tag != null)
                            {
								Album = mediaInfo.Result.Tag.Album;
								Title = mediaInfo.Result.Tag.Title;
								Genre = mediaInfo.Result.Tag.JoinedGenres;
								AlbumArtists = mediaInfo.Result.Tag.JoinedAlbumArtists;
								ContributingArtists = mediaInfo.Result.Tag.JoinedPerformers;
								Composers = mediaInfo.Result.Tag.JoinedComposers;
                                Year = mediaInfo.Result.Tag.Year > 0 ? mediaInfo.Result.Tag.Year : null;
								Track = mediaInfo.Result.Tag.Track > 0 ? mediaInfo.Result.Tag.Track : null;
								TrackCount = mediaInfo.Result.Tag.TrackCount > 0 ? mediaInfo.Result.Tag.TrackCount : null;
								Picture = mediaInfo.Result.Tag.Pictures?.Length > 0 ? mediaInfo.Result.Tag.Pictures[0].Data.Data : null;
							}
						}
					};
				}

				if (mediaInfo.IsFaulted)
                {
                    IsImage = false;
                    IsVideo = false;
                    IsAudio= false;
				}

                return MediaProperties;
			}
        }
		private NotifyTask<TagLib.File> mediaInfo;

        public int? Width { get => MediaInfo != null ? MediaProperties.Width : null; set => MediaProperties.Width = value; }

		public int? Height { get =>  MediaInfo != null ? MediaProperties.Height : null; set => MediaProperties.Height = value; }

		public TimeSpan? Duration { get => MediaInfo != null ? MediaProperties.Duration : null; set => MediaProperties.Duration = value; }

		public int? AudioBitrate { get => MediaInfo != null ? MediaProperties.AudioBitrate : null; set => MediaProperties.AudioBitrate = value; }

		public int? AudioChannels { get => MediaInfo != null ? MediaProperties.AudioChannels : null; set => MediaProperties.AudioChannels = value; }

		public int? AudioSampleRate { get => MediaInfo != null ? MediaProperties.AudioSampleRate : null; set => MediaProperties.AudioSampleRate = value; }

		public string Album { get => MediaInfo != null ? MediaProperties.Album : null; set => MediaProperties.Album = value; }

		public string Title { get => MediaInfo != null ? MediaProperties.Title : null; set => MediaProperties.Title = value; }

		public string Genre { get => MediaInfo != null ? MediaProperties.Genre : null; set => MediaProperties.Genre = value; }

		public string AlbumArtists { get => MediaInfo != null ? MediaProperties.AlbumArtists : null; set => MediaProperties.AlbumArtists = value; }

		public string ContributingArtists { get => MediaInfo != null ? MediaProperties.ContributingArtists : null; set => MediaProperties.ContributingArtists = value; }

		public string Composers { get => MediaInfo != null ? MediaProperties.Composers : null; set => MediaProperties.Composers = value; }

		public uint? Year { get => MediaInfo != null ? MediaProperties.Year : null; set => MediaProperties.Year = value; }

		public uint? Track { get => MediaInfo != null ? MediaProperties.Track : null; set => MediaProperties.Track = value; }

		public uint? TrackCount { get => MediaInfo != null ? MediaProperties.TrackCount : null; set => MediaProperties.TrackCount = value; }

		public byte[] Picture { get => MediaInfo != null ? MediaProperties.Picture : null; set => MediaProperties.Picture = value; }

		public dynamic MediaProperties { get; private set; } = new ExpandoObject();

		private async Task<TagLib.File> ReadMediaInfo()
        {
            try
            {
				if (IsMedia)
                {
					TagLib.File file = await Task.Run(() => TagLib.File.Create(FullPath));
                    if (file?.Properties != null)
                        return file;
				}

                return null;
			}
            catch (Exception)
            {
                return null;
            }
        }

        private bool SupportedMimeType;

		#endregion

		public virtual ImageSource SmallIcon
        {
            get
            {
                if (smallIcon == null)
                {
                    smallIcon = NotifyTask.Create(IconHelper.GetIconAsync(FullPath, Extension, 16));
                    smallIcon.PropertyChanged += (s, e) =>
                    {
                        if (e.PropertyName == nameof(NotifyTask.IsCompleted) && smallIcon.IsCompleted)
                            RaisePropertyChanged(SmallIconChangedEventArgs);
                    };
                }

                if (smallIcon.IsFaulted)
                    return null;

                if (smallIcon.IsCompleted && smallIcon.Result == null)
                {
                    smallIcon = null;
                    return null;
                }

                return smallIcon.IsCompleted ? smallIcon.Result : null;
            }
        }
        private NotifyTask<ImageSource> smallIcon;

        public virtual ImageSource MediumIcon
        {
            get
            {
                if (mediumIcon == null)
                {
                    mediumIcon = NotifyTask.Create(IconHelper.GetIconAsync(FullPath, Extension, 32));
                    mediumIcon.PropertyChanged += (s, e) =>
                    {
                        if (e.PropertyName == nameof(NotifyTask.IsCompleted) && mediumIcon.IsCompleted)
                            RaisePropertyChanged(MediumIconChangedEventArgs);
                    };
                }

                if (mediumIcon.IsFaulted)
                    return null;

                if (mediumIcon.IsCompleted && mediumIcon.Result == null)
                {
                    mediumIcon = null;
                    return null;
                }

                return mediumIcon.IsCompleted ? mediumIcon.Result : null;
            }
        }
        private NotifyTask<ImageSource> mediumIcon;

        public virtual ImageSource LargeIcon
        {
            get
            {
                if (largeIcon == null)
                {
                    largeIcon = NotifyTask.Create(IconHelper.GetIconAsync(FullPath, Extension, 48));
                    largeIcon.PropertyChanged += (s, e) =>
                    {
                        if (e.PropertyName == nameof(NotifyTask.IsCompleted) && largeIcon.IsCompleted)
                            RaisePropertyChanged(LargeIconChangedEventArgs);
                    };
                }

                if (largeIcon.IsFaulted)
                    return null;

                if (largeIcon.IsCompleted && largeIcon.Result == null)
                {
                    largeIcon = null;
                    return null;
                }

                return largeIcon.IsCompleted ? largeIcon.Result : null;
            }
        }
        private NotifyTask<ImageSource> largeIcon;

        public virtual ImageSource ThumbnailImage
        {
            get
            {
                if (ThumbnailHelper.ThumbnailExists(FullPath) == false)
                    return ExtraLargeIcon;

                if (thumbnailImage == null)
                {
                    thumbnailImage = NotifyTask.Create(ThumbnailHelper.GetThumbnailImage(FullPath));
                    thumbnailImage.PropertyChanged += (s, e) =>
                    {
                        if (e.PropertyName == nameof(NotifyTask.IsCompleted) && thumbnailImage.IsCompleted)
                            RaisePropertyChanged(ThumbnailImageChangedEventArgs);
                    };
                }

                return thumbnailImage.IsCompleted ? thumbnailImage.Result : ExtraLargeIcon;
            }
        }
        private NotifyTask<ImageSource> thumbnailImage;

        public virtual ImageSource ExtraLargeIcon
        {
            get
            {
                if (extraLargeIcon == null)
                {
                    extraLargeIcon = NotifyTask.Create(IconHelper.GetIconAsync(FullPath, Extension, 256));
                    extraLargeIcon.PropertyChanged += (s, e) =>
                    {
                        if (e.PropertyName == nameof(NotifyTask.IsCompleted) && extraLargeIcon.IsCompleted)
                        {
                            RaisePropertyChanged(ExtraLargeIconChangedEventArgs);
                            RaisePropertyChanged(ThumbnailImageChangedEventArgs);
                        }
                    };
                }

                if (extraLargeIcon.IsFaulted)
                    return null;

                if (extraLargeIcon.IsCompleted && extraLargeIcon.Result == null)
                {
                    extraLargeIcon = null;
                    return null;
                }

                return extraLargeIcon.IsCompleted ? extraLargeIcon.Result : null;
            }
        }
        private NotifyTask<ImageSource> extraLargeIcon;

        public ICollection<TagFolder> Tags
        {
            get
            {
                if (tags == null)
					tags = App.TagManager.GetTagFolders(FullPath);

				return tags;
            }
            set
            {
                if (tags != value)
                {
                    tags = value;
					RaisePropertyChanged(TagsChangedEventArgs);
					RaisePropertyChanged(AllTagsChangedEventArgs);
                }
            }
        }
        private ICollection<TagFolder> tags;

        public string AllTags => Tags != null ? Tags.Select(x => x.Name).Join("; ") : null;

		#endregion

		#region Methods

		public override string ToString()
        {
            return Name;
        }

        public void BeginEdit()
        {

        }

        public void EndEdit()
        {
            string newName = Name.Trim() + Extension;
            if (newName == FullName)
                return;

            bool successful = Utilities.RenameFile(FullPath, newName);
            if (!successful)
                CancelEdit();
        }

        public void CancelEdit()
        {
            if (IsDirectory)
                Name = FullName;
            else
                Name = Path.GetFileNameWithoutExtension(FullPath);
        }

        private void Rename(string oldPath, string newPath)
        {
            FileModelCache.TryRemove(FullPath, out _);

            FullPath = FullPath.Replace(oldPath, newPath);
            ParentPath = ParentPath.Replace(oldPath, newPath);

            FileModelCache.TryAdd(FullPath, this);

            if (Children != null)
            {
                foreach (FileModel child in Children)
                    child.Rename(oldPath, newPath);
            }
        }

        public virtual async Task EnumerateChildren()
        {
            if (IsDirectory)
            {
                List<FileModel> items = new List<FileModel>();
                List<Tuple<FileModel, FileSystemInfo>> updatedItems = new List<Tuple<FileModel, FileSystemInfo>>();

                await Task.Run(() =>
                {
                    DirectoryInfo directoryInfo = new DirectoryInfo(FullPath);
                    foreach (FileSystemInfo fileSystemInfo in directoryInfo.EnumerateFileSystemInfos())
                    {
                        if (FileModelCache.TryGetValue(fileSystemInfo.FullName, out FileModel fileModel))
                        {
                            var tuple = Tuple.Create(fileModel, fileSystemInfo);
                            updatedItems.Add(tuple);
                        }
                        else
                        {
                            fileModel = new FileModel();
                            fileModel.Initialize(fileSystemInfo, this);

                            FileModelCache.TryAdd(fileSystemInfo.FullName, fileModel);
                        }

                        items.Add(fileModel);
                    }
                });

                updatedItems.ForEach(x => x.Item1.Update(x.Item2));
                if (items.Count > 0)
                    LargestFileSize = items.Max(x => x.Size);

                Children = new FileModelCollection(items);
            }
        }

        #endregion

        #region Constructors

        public static FileModel Create(string path)
        {
            if (FileModelCache.TryGetValue(path, out FileModel fileModel))
                return fileModel;

            if (Directory.Exists(path))
                return Create(new DirectoryInfo(path));
            else if (System.IO.File.Exists(path))
                return Create(new FileInfo(path));
            
            if (FileSystemHelper.IsNetworkHost(path) && NetworkHostAccessible(path))
                return CreateNetworkHost(path);

            return null;
        }

        public static FileModel Create(FileSystemInfo fileSystemInfo, FileModel parentModel = null)
        {
            if (FileModelCache.TryGetValue(fileSystemInfo.FullName, out FileModel fileModel))
				return fileModel;

			fileModel = new FileModel();

            if (fileSystemInfo is LinkFileInfo linkFileInfo)
				fileModel.Initialize(linkFileInfo, parentModel);
            else
                fileModel.Initialize(fileSystemInfo, parentModel);

            FileModelCache.TryAdd(fileSystemInfo.FullName, fileModel);

            return fileModel;
        }

        protected FileModel()
        {
			MediaProperties.Width = null;
			MediaProperties.Height = null;
			MediaProperties.Duration = null;
			MediaProperties.AudioBitrate = null;
			MediaProperties.AudioChannels = null;
			MediaProperties.AudioSampleRate = null;
			MediaProperties.Album = null;
			MediaProperties.Title = null;
			MediaProperties.Genre = null;
			MediaProperties.AlbumArtists = null;
			MediaProperties.ContributingArtists = null;
			MediaProperties.Composers = null;
			MediaProperties.Year = null;
			MediaProperties.Track = null;
			MediaProperties.TrackCount = null;
			MediaProperties.Picture = null;

			((INotifyPropertyChanged)MediaProperties).PropertyChanged += (s, e) => { RaisePropertyChanged(new PropertyChangedEventArgs(e.PropertyName)); };
		}

        protected void Initialize(FileSystemInfo fileSystemInfo, FileModel parentModel = null)
        {
            FullName = fileSystemInfo.Name;
            FullPath = fileSystemInfo.FullName;

            IsDrive = FileSystemHelper.IsDrive(FullPath);
            IsDirectory = fileSystemInfo.Attributes.HasFlag(FileAttributes.Directory);
            IsHidden = fileSystemInfo.Attributes.HasFlag(FileAttributes.Hidden);
            IsSystem = fileSystemInfo.Attributes.HasFlag(FileAttributes.System);

            DateCreated = fileSystemInfo.CreationTime;
            DateModified = fileSystemInfo.LastWriteTime;
            DateAccessed = fileSystemInfo.LastAccessTime;

            if (IsDrive)
            {
                DriveInfo driveInfo = new DriveInfo(FullPath);
                Size = driveInfo.TotalSize;
                FreeSpace = driveInfo.TotalFreeSpace;

                using(ShellItem shellItem = new ShellItem(FullPath))
                {
                    Name = shellItem.FileInfo.DisplayName;
                    FullName = shellItem.FileInfo.DisplayName;
                    Description = shellItem.FileInfo.TypeName;
                }         

                IsHidden = false;
                IsSystem = false;
            }
            else if (IsDirectory)
            {
                Name = fileSystemInfo.Name;
                Extension = String.Empty;
                Description = Properties.Resources.Folder;
            }
            else
            {
                Name = Path.GetFileNameWithoutExtension(fileSystemInfo.Name);
                Extension = fileSystemInfo.Extension;
                Description = FileSystemHelper.GetFileFriendlyDocName(Extension);

                if (fileSystemInfo is FileInfo fileInfo)
                    Size = fileInfo.Length;

                MimeType = MimeTypeMap.GetMimeType(Extension);
                IsImage = MimeType?.StartsWith("image") == true;
                IsVideo = MimeType?.StartsWith("video") == true;
                IsAudio = MimeType?.StartsWith("audio") == true;

				if (FileTypes.AvailableTypes.ContainsKey(MimeType) || IsMedia)
                    SupportedMimeType = true;

                if (Extension.OrdinalEndsWith(".lnk"))
                {
                    using (ShellLink shellLink = fileSystemInfo.GetShellLinkFromFileInfo(false))
                    {
                        IsLink = true;
                        LinkPath = shellLink.TargetPath;
                        IsLinkDirectory = shellLink.Target.IsFolder;
                        IsLinkValid = (IsLinkDirectory && Directory.Exists(shellLink.TargetPath)) || System.IO.File.Exists(shellLink.TargetPath);
                    }
                }
            }

            Parent = parentModel;
            if (Parent == null)
				Parent = Create(FileSystemHelper.GetParentFolderPath(FullPath));

            if (Parent != null)
            {
				ParentPath = Parent.IsRoot ? FileSystemHelper.GetParentFolderPath(FullPath) : Parent.FullPath;
				ParentName = IsPathRooted ? FileSystemHelper.GetFolderName(ParentPath) : Parent.Name;
			}
        }

		protected void Initialize(LinkFileInfo linkFileInfo, FileModel parentModel = null)
		{
			FullName = linkFileInfo.Name;
			FullPath = linkFileInfo.FullName;

			IsDirectory = linkFileInfo.Attributes.HasFlag(FileAttributes.Directory);
			IsHidden = linkFileInfo.Attributes.HasFlag(FileAttributes.Hidden);
			IsSystem = linkFileInfo.Attributes.HasFlag(FileAttributes.System);

			DateCreated = linkFileInfo.CreationTime;
			DateModified = linkFileInfo.LastWriteTime;
			DateAccessed = linkFileInfo.LastAccessTime;

            IsLink = true;
            IsLinkDirectory = IsDirectory;
			LinkPath = linkFileInfo.LinkPath;
			IsLinkValid = linkFileInfo.Exists;

			if (!IsLinkValid)
            {
                smallIcon = NotifyTask.Create(Task.FromResult(FontIconHelper.ErrorIcon));
				mediumIcon = NotifyTask.Create(Task.FromResult(FontIconHelper.ErrorIcon));
				largeIcon = NotifyTask.Create(Task.FromResult(FontIconHelper.ErrorIcon));
				extraLargeIcon = NotifyTask.Create(Task.FromResult(FontIconHelper.ErrorIcon));
                thumbnailImage = NotifyTask.Create(Task.FromResult(FontIconHelper.ErrorIcon));
			}

			if (IsDirectory)
			{
				Name = linkFileInfo.Name;
				Extension = String.Empty;
				Description = Properties.Resources.Folder;
			}
			else
			{
				Name = Path.GetFileNameWithoutExtension(linkFileInfo.Name);
				Extension = linkFileInfo.Extension;
				Description = FileSystemHelper.GetFileFriendlyDocName(Extension);
				Size = linkFileInfo.Length;

				MimeType = MimeTypeMap.GetMimeType(Extension);
				IsImage = MimeType?.StartsWith("image") == true;
				IsVideo = MimeType?.StartsWith("video") == true;
				IsAudio = MimeType?.StartsWith("audio") == true;
			}

			Parent = parentModel;
			if (Parent == null && linkFileInfo.Parent.Exists)
				Parent = Create(linkFileInfo.Parent);

            ParentPath = linkFileInfo.Parent.FullName;
            ParentName = linkFileInfo.Parent.Name;

			PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(FullPath))
                {
                    FileModelCache.TryRemove(linkFileInfo.FullName, out _);

					LinkPath = null;
					IsLink = false;
					IsLinkValid = false;
					IsLinkDirectory = false;                    

                    if (IsDirectory)
                        Initialize(new DirectoryInfo(FullPath));
                    else
						Initialize(new FileInfo(FullPath));

					smallIcon = null;
					mediumIcon = null;
					largeIcon = null;
					extraLargeIcon = null;

					RaisePropertyChanged(SmallIconChangedEventArgs);
					RaisePropertyChanged(MediumIconChangedEventArgs);
					RaisePropertyChanged(LargeIconChangedEventArgs);
					RaisePropertyChanged(ExtraLargeIconChangedEventArgs);
                    RaisePropertyChanged(SizeChangedEventArgs);

					FileModelCache.TryAdd(FullPath, this);
				}
            };
		}

		protected void Update(FileSystemInfo fileSystemInfo)
        {
            IsHidden = fileSystemInfo.Attributes.HasFlag(FileAttributes.Hidden);
            IsSystem = fileSystemInfo.Attributes.HasFlag(FileAttributes.System);

            DateCreated = fileSystemInfo.CreationTime;
            DateModified = fileSystemInfo.LastWriteTime;
            DateAccessed = fileSystemInfo.LastAccessTime;

            if (fileSystemInfo is FileInfo fileInfo)
                Size = fileInfo.Length;

            MimeType = MimeTypeMap.GetMimeType(Extension);
            IsImage = MimeType?.StartsWith("image") == true;
            IsVideo = MimeType?.StartsWith("video") == true;
            IsAudio = MimeType?.StartsWith("audio") == true;
            mediaInfo = null;
        }

        protected void ChangeExtension(string newExtension)
        {
            Extension = newExtension;
            Description = FileSystemHelper.GetFileFriendlyDocName(Extension);

            smallIcon = null;
            mediumIcon = null;
            largeIcon = null;
            extraLargeIcon = null;

            RaisePropertyChanged(SmallIconChangedEventArgs);
            RaisePropertyChanged(MediumIconChangedEventArgs);
            RaisePropertyChanged(LargeIconChangedEventArgs);
            RaisePropertyChanged(ExtraLargeIconChangedEventArgs);

            MimeType = MimeTypeMap.GetMimeType(Extension);
            IsImage = MimeType?.StartsWith("image") == true;
            IsVideo = MimeType?.StartsWith("video") == true;
            IsAudio = MimeType?.StartsWith("audio") == true;
            mediaInfo = null;
        }

		#endregion

		#region Static

		private static readonly ConcurrentDictionary<String, FileModel> FileModelCache = new ConcurrentDictionary<String, FileModel>(StringComparer.OrdinalIgnoreCase);

        private static PropertyChangedEventArgs SmallIconChangedEventArgs = new PropertyChangedEventArgs(nameof(SmallIcon));

        private static PropertyChangedEventArgs MediumIconChangedEventArgs = new PropertyChangedEventArgs(nameof(MediumIcon));

        private static PropertyChangedEventArgs LargeIconChangedEventArgs = new PropertyChangedEventArgs(nameof(LargeIcon));

        private static PropertyChangedEventArgs ExtraLargeIconChangedEventArgs = new PropertyChangedEventArgs(nameof(ExtraLargeIcon));

        private static PropertyChangedEventArgs ThumbnailImageChangedEventArgs = new PropertyChangedEventArgs(nameof(ThumbnailImage));

		private static PropertyChangedEventArgs TagsChangedEventArgs = new PropertyChangedEventArgs(nameof(Tags));

		private static PropertyChangedEventArgs AllTagsChangedEventArgs = new PropertyChangedEventArgs(nameof(AllTags));

		static FileModel()
        {
            QuickAccess = new QuickAccessModel();
            Computer = new ComputerModel();
            Network = new NetworkModel();
            RecycleBin = new RecycleBinModel();
            TagRoot = new TagRootModel();

            Messenger.Default.Register(App.Current, (NotificationMessage message) =>
            {
                if (message.NotificationType == NotificationType.Add)
                {
                    string parentPath = FileSystemHelper.GetParentFolderPath(message.Path);
                    if (FileModelCache.TryGetValue(parentPath, out FileModel parent))
                    {
                        if (parent.Children == null)
                            return;

                        string parsingName = FileSystemHelper.GetFileParsingName(message.Path);
                        if (String.IsNullOrEmpty(parsingName))
                            return;

                        FileSystemInfo fileSystemInfo;
                        if (Directory.Exists(parsingName))
                            fileSystemInfo = new DirectoryInfo(parsingName);
                        else
                            fileSystemInfo = new FileInfo(parsingName);

                        if (FileModelCache.TryGetValue(parsingName, out FileModel fileModel))
                        {
							fileModel.Initialize(fileSystemInfo, parent);

                            if (!parent.Children.Contains(fileModel))
								parent.Children.Add(fileModel);
						}
                        else
                        {
                            fileModel = FileModel.Create(fileSystemInfo, parent);
                            parent.Children.Add(fileModel);
                        }

                        if (fileModel.Size > parent.LargestFileSize)
                            parent.LargestFileSize = fileModel.Size;
                    }
                }
                else if (message.NotificationType == NotificationType.Remove)
                {
					if (FileModelCache.ContainsKey(message.Path))
                    {
						FileModelCache.TryRemove(message.Path, out FileModel fileModel);

						if (fileModel.Parent?.Children != null)
						{
							fileModel.Parent.Children.Remove(fileModel);

							if (fileModel.Parent.LargestFileSize == fileModel.Size && fileModel.Parent.Children.Count > 0)
								fileModel.Parent.LargestFileSize = fileModel.Parent.Children.Max(x => x.Size);
						}

						string parentPath = FileSystemHelper.GetParentFolderPath(message.Path);
						if (FileModelCache.TryGetValue(parentPath, out FileModel parent) && parent != fileModel.Parent && parent.Children != null)
						{
							parent.Children.Remove(fileModel);

							if (parent.LargestFileSize == fileModel.Size && parent.Children.Count > 0)
								parent.LargestFileSize = parent.Children.Max(x => x.Size);
						}

                        if (fileModel.Tags?.Count > 0 && TagRoot.Children != null)
                        {
                            foreach (TagFolder tagFolder in fileModel.Tags)
                            {
                                TagFolderModel tagFolderModel = TagRoot.Children.OfType<TagFolderModel>().FirstOrDefault(x => x.TagFolder == tagFolder);
								tagFolderModel.Children?.Remove(fileModel);
							}
                        }
					}
                }
                else if (message.NotificationType == NotificationType.Rename)
                {
                    if (FileModelCache.ContainsKey(message.Path))
                    {
                        if (FileModelCache.TryGetValue(message.NewPath, out FileModel fileModel) && message.NewPath.OrdinalEquals(fileModel.FullPath))
                            return;

                        FileModelCache.TryRemove(message.Path, out fileModel);
                        FileModelCache.TryAdd(message.NewPath, fileModel);

                        string parsingName = FileSystemHelper.GetFileParsingName(message.NewPath);
                        if (String.IsNullOrEmpty(parsingName))
                            return;
                        
                        fileModel.FullName = Path.GetFileName(parsingName);
                        fileModel.FullPath = parsingName;

                        if (fileModel.IsDirectory)
                        {
                            fileModel.Name = fileModel.FullName;
                        }
                        else
                        {
                            fileModel.Name = Path.GetFileNameWithoutExtension(parsingName);

                            string extension = Path.GetExtension(parsingName);
                            if (fileModel.Extension.OrdinalEquals(extension) == false)
                                fileModel.ChangeExtension(extension);
                        }                        

                        if (fileModel.Children != null)
                        {
                            foreach (FileModel item in fileModel.Children)
                            {
                                item.ParentName = fileModel.Name;
                                item.Rename(message.Path, message.NewPath);
                            }
                        }
                    }
                }
                else if (message.NotificationType == NotificationType.Update)
                {
                    if (FileModelCache.TryGetValue(message.Path, out FileModel fileModel))
                    {
                        if (fileModel.IsRoot || fileModel.IsDrive)
                            return;

                        long oldSize = fileModel.Size;

                        if (Directory.Exists(message.Path))
                            fileModel.Update(new DirectoryInfo(message.Path));
                        else
                            fileModel.Update(new FileInfo(message.Path));

                        if (fileModel.Parent?.LargestFileSize == oldSize || fileModel.Parent?.LargestFileSize < fileModel.Size)
                            fileModel.Parent.LargestFileSize = fileModel.Size;
                    }
                }
                else if (message.NotificationType == NotificationType.Recycle)
                {
                    if (RecycleBin.Children != null)
                    {
                        ShellItem shellItem = new ShellItem(message.Path);
                        if (shellItem.Name.OrdinalContains(FileSystemHelper.RecycleBinVirtualPath))
                            return;

                        FileModel fileModel = RecycleBin.CreateRecycledFileModel(shellItem);
                        if (fileModel != null)
                        {
                            RecycleBin.Children.Add(fileModel);

                            if (fileModel.Size > RecycleBin.LargestFileSize)
                                RecycleBin.LargestFileSize = fileModel.Size;
                        }
                    }
                }
                else if (message.NotificationType == NotificationType.Restore)
                {
                    if (RecycleBin.Children != null)
                    {
                        if (FileModelCache.TryGetValue(message.Path, out FileModel fileModel))
                            RecycleBin.Children.Remove(fileModel);
                    }
                }
            });

            Settings.Default.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName.StartsWith("Thumbnail"))
                {
                    FileModelCache.Values.ForEach(x => x.thumbnailImage = null);
                    FileModelCache.Values.ForEach(x => x.RaisePropertyChanged(ThumbnailImageChangedEventArgs));
                }
            };
        }

        #endregion

        #region QuickAccess

        public static FileModel QuickAccess { get; private set; }

        public static void AddToQuickAccess(FileModel fileModel)
        {
            if (fileModel?.IsDirectory == true)
                QuickAccess.Children.Add(fileModel);
        }

        public static void RemoveFromQuickAccess(FileModel fileModel)
        {
            if (fileModel?.IsDirectory == true && QuickAccess.Children.Contains(fileModel))
                QuickAccess.Children.Remove(fileModel);
        }

        private class QuickAccessModel : FileModel
        {
            public QuickAccessModel()
            {
                using (ShellFolder shellFolder = new ShellFolder(FileSystemHelper.QuickAccessPath))
                {
                    Name = shellFolder.Name;
                    FullName = shellFolder.Name;
                    FullPath = FileSystemHelper.QuickAccessPath;

                    IsRoot = true;
                    IsDirectory = true;
                    ParentPath = String.Empty;

                    FileModelCache.TryAdd(Name, this);
                    FileModelCache.TryAdd(FullPath, this);
                }

                EnumerateChildren();
            }

            public override Task EnumerateChildren()
            {
                IList<string> folders = FileSystemHelper.GetQuickAccess();
                Children = new FileModelCollection();

                foreach (string folder in folders)
                {
                    if (Directory.Exists(folder))
                        Children.Add(Create(new DirectoryInfo(folder), this));
                }

                return Task.CompletedTask;
            }
        }

        #endregion

        #region Computer

        public static FileModel Computer { get; private set; }

        private class ComputerModel : FileModel
        {
            public ComputerModel()
            {
                using (ShellFolder shellFolder = new ShellFolder(FileSystemHelper.ComputerPath))
                {
                    Name = shellFolder.Name;
                    FullName = shellFolder.Name;
                    FullPath = FileSystemHelper.ComputerPath;

                    IsRoot = true;
                    IsDirectory = true;
                    ParentPath = String.Empty;

                    FileModelCache.TryAdd(Name, this);
                    FileModelCache.TryAdd(FullPath, this);
                }

                EnumerateChildren();              
            }

            public override Task EnumerateChildren()
            {
                DriveInfo[] drives = DriveInfo.GetDrives();
                Children = new FileModelCollection(drives.Where(x => x.IsReady).Select(x => Create(x.RootDirectory, this)));

                return Task.CompletedTask;
            }
        }

        #endregion

        #region Network

        public static FileModel Network { get; private set; }

        public static bool FolderExists(string path)
        {
            if (FileModelCache.ContainsKey(path))
                return true;

            return Directory.Exists(path);
        }

        private class NetworkModel : FileModel
        {
            public NetworkModel()
            {
                using(ShellFolder shellFolder = new ShellFolder(FileSystemHelper.NetworkPath))
                {
                    Name = shellFolder.Name;
                    FullName = shellFolder.Name;
                    FullPath = FileSystemHelper.NetworkPath;

                    IsRoot = true;
                    IsDirectory = true;
                    ParentPath = String.Empty;

                    FileModelCache.TryAdd(Name, this);
                    FileModelCache.TryAdd(FullPath, this);
                }

                EnumerateChildren();
            }

            public override Task EnumerateChildren()
            {
                if (Children == null)
                    Children = new FileModelCollection();

                foreach (FileModel host in Children)
                {
                    if (!NetworkHostAccessible(host.FullPath))
                    {
                        FileModelCache.TryRemove(host.FullPath, out _);
                        Children.Remove(host);
                    }
                }

                return Task.CompletedTask;
            }
        }

        private class NetworkHostModel : FileModel
        {
            public NetworkHostModel(string path)
            {
                Name = FileSystemHelper.GetHostName(path); ;
                FullName = Name;
                FullPath = path;
                Extension = String.Empty;

                IsRoot = true;
                IsDirectory = true;

                Parent = Network;
                ParentPath = FileSystemHelper.NetworkPath;

                FileModelCache.TryAdd(FullPath, this);
            }

            public async override Task EnumerateChildren()
            {
                List<FileModel> items = new List<FileModel>();
                List<Tuple<FileModel, ShellFileInfo>> updatedItems = new List<Tuple<FileModel, ShellFileInfo>>();

                await Task.Run(() =>
                {
                    using (ShellFolder shellFolder = new ShellFolder(FullPath))
                    {
                        foreach (ShellItem shellItem in shellFolder.EnumerateChildren(FolderItemFilter.Folders))
                        {
                            try
                            {
                                if (FileModelCache.TryGetValue(shellItem.ParsingName, out FileModel fileModel))
                                {
                                    var tuple = Tuple.Create(fileModel, shellItem.FileInfo);
                                    updatedItems.Add(tuple);
                                }
                                else
                                {
                                    fileModel = new FileModel();
                                    fileModel.Initialize(shellItem.FileInfo, this);

                                    FileModelCache.TryAdd(shellItem.ParsingName, fileModel);                                    
                                }

                                items.Add(fileModel);
                                FileSystemWatcherHelper.RegisterDirectoryWatcher(shellItem.ParsingName);
                            }
                            catch { continue; }
                        }
                    }
                });

                updatedItems.ForEach(x => x.Item1.Update(x.Item2));
                Children = new FileModelCollection(items);
            }
        }

        public static bool NetworkHostAccessible(string path)
        {
            if (!FileSystemHelper.IsNetworkHost(path))
                return false;

            try
            {
                ShellFolder shellFolder = new ShellFolder(path);
                foreach (var item in shellFolder.EnumerateChildIds(FolderItemFilter.Folders))
                    return true;

                return false;
            }
            catch
            {
                return false;
            }
        }

        public static FileModel CreateNetworkHost(string path)
        {
            if (FileSystemHelper.IsNetworkHost(path))
            {
                using (ShellFolder shellFolder = new ShellFolder(path))
                {
                    if (FileModelCache.TryGetValue(shellFolder.ParsingName, out FileModel host))
                        return host;

                    host = new NetworkHostModel(shellFolder.ParsingName);
                    Network.Children.Add(host);

                    return host;
                }
            }

            return null;
        }

        #endregion

        #region RecycleBin

        public static FileModel RecycleBin { get; private set; }

        private class RecycleBinModel : FileModel
        {
            public RecycleBinModel()
            {
                using (ShellFolder shellFolder = new ShellFolder(FileSystemHelper.RecycleBinPath))
                {
                    Name = shellFolder.Name;
                    FullName = shellFolder.Name;
                    FullPath = FileSystemHelper.RecycleBinPath;

                    IsRoot = true;
                    IsDirectory = true;
                    IsRecycleBin = true;
                    ParentPath = String.Empty;

                    FileModelCache.TryAdd(Name, this);
                    FileModelCache.TryAdd(FullPath, this);
                }
            }

            public async override Task EnumerateChildren()
            {
                List<FileModel> items = new List<FileModel>();

                await Task.Run(() =>
                {
                    using (ShellFolder shellFolder = new ShellFolder(FullPath))
                    {
                        foreach (ShellItem shellItem in shellFolder.EnumerateChildren(FolderItemFilter.Folders | FolderItemFilter.NonFolders))
                        {
                            FileModel fileModel = CreateRecycledFileModel(shellItem);
                            if (fileModel != null)
                                items.Add(fileModel);
                        }
                    }
                });
                
                Children = new FileModelCollection(items);
                if (items.Count > 0)
                    LargestFileSize = items.Max(x => x.Size);
            }
        }

        private FileModel CreateRecycledFileModel(ShellItem shellItem)
        {
            try
            {
                if (!FileModelCache.TryGetValue(shellItem.ParsingName, out FileModel fileModel))
                    fileModel = new FileModel();
 
                fileModel.Parent = this;
                fileModel.ParentName = Name;
                fileModel.ParentPath = FullPath;

                fileModel.Name = Path.GetFileNameWithoutExtension(shellItem.Name);
                fileModel.FullName = Path.GetFileName(shellItem.Name);
                fileModel.FullPath = shellItem.ParsingName;

                fileModel.IsDrive = false;
                fileModel.IsDirectory = false;
                fileModel.IsHidden = shellItem.FileInfo.Attributes.HasFlag(FileAttributes.Hidden);
                fileModel.IsSystem = shellItem.FileInfo.Attributes.HasFlag(FileAttributes.System);

                fileModel.DateCreated = shellItem.FileInfo.CreationTime;
                fileModel.DateModified = shellItem.FileInfo.LastWriteTime;
                fileModel.DateAccessed = shellItem.FileInfo.LastAccessTime;

                if (shellItem.FileInfo.Attributes.HasFlag(FileAttributes.Directory))
                {
                    fileModel.Extension = String.Empty;
                    fileModel.Description = Properties.Resources.Folder;
                }
                else
                {
                    fileModel.Extension = shellItem.FileInfo.Extension;
                    fileModel.Description = FileSystemHelper.GetFileFriendlyDocName(fileModel.Extension);

                    fileModel.Size = shellItem.FileInfo.Length;
                }

                fileModel.OriginalPath = shellItem.Name;
                fileModel.OriginalLocation = Path.GetDirectoryName(shellItem.Name);

                FILETIME fileTime = shellItem.Properties.GetProperty<FILETIME>(PROPERTYKEY.System.Recycle.DateDeleted);
                fileModel.DateDeleted = fileTime.ToDateTime();

                FileModelCache.TryAdd(shellItem.ParsingName, fileModel);
                return fileModel;
            }
            catch 
            {
                return null;
            }
        }

		#endregion

		#region Tags

        public static FileModel TagRoot { get; private set; }

        private class TagRootModel : FileModel
        {
            public TagRootModel() 
            {
				Name = Properties.Resources.Tags;
				FullName = Properties.Resources.Tags;
				FullPath = Properties.Resources.Tags;

				IsRoot = true;
				IsDirectory = true;
				ParentPath = String.Empty;

				FileModelCache.TryAdd(FullPath, this);

                App.Repository.TagFolders.CollectionChanged += (s, e) =>
                {
                    if (e.Action == NotifyCollectionChangedAction.Remove)
                    {
						foreach (TagFolder tagFolder in e.OldItems.OfType<TagFolder>())
                        {
							foreach (FileSystemInfo fileSystemInfo in App.TagManager.GetTaggedFiles(tagFolder))
							{
                                App.TagManager.RemoveFileTag(fileSystemInfo.FullName, tagFolder);
                                if (FileModelCache.TryGetValue(fileSystemInfo.FullName, out FileModel fileModel))
                                    fileModel.Tags = App.TagManager.GetTagFolders(fileSystemInfo.FullName);
							}
						}
                    }

                    if (Children == null)
                        return;

                    switch (e.Action)
                    {
                        case NotifyCollectionChangedAction.Add:
                            foreach (TagFolder tagFolder in e.NewItems.OfType<TagFolder>())
								Children.Add(new TagFolderModel(tagFolder));
							break;

                        case NotifyCollectionChangedAction.Remove:
                            List<TagFolderModel> removed = Children.OfType<TagFolderModel>().Where(x => e.OldItems.Contains(x.TagFolder)).ToList();
                            foreach (FileModel child in removed)
                                Children.Remove(child);
							break;
                    }
                };
			}

            public void CreateTagFolder(string name, string iconData, string iconColor)
            {
				TagFolder tagFolder = new TagFolder
				{
					Name = name,
					IconData = iconData,
					IconColor = iconColor,
				};

				App.Repository.TagFolders.Add(tagFolder);
                Children.Add(new TagFolderModel(tagFolder));
			}

			public override ImageSource SmallIcon
            {
                get
                {
                    if (smallIcon == null)
                        smallIcon = FontIconHelper.GetIconImage(PackIconFontAwesomeKind.TagsSolid, "#FFFDD835");
                    
					return smallIcon;
                }
            }
            private new ImageSource smallIcon;

			public override ImageSource MediumIcon => SmallIcon;

			public override ImageSource LargeIcon => SmallIcon;

			public override ImageSource ExtraLargeIcon => SmallIcon;

			public async override Task EnumerateChildren()
            {
				List<FileModel> items = new List<FileModel>();

                await Task.Run(() =>
                {
					foreach (TagFolder tagFolder in App.Repository.TagFolders.OrderBy(x => x.Name))
						items.Add(new TagFolderModel(tagFolder));
				});

				Children = new FileModelCollection(items);
			}
		}

        private class TagFolderModel : FileModel
        {
            public TagFolder TagFolder { get; }

			public TagFolderModel(TagFolder tagFolder)
            {
				TagFolder = tagFolder;
                TagFolder.PropertyChanged += (s, e) =>
                {
                    RaisePropertyChanged(DateModifiedChangedEventArgs);

					if (e.PropertyName == nameof(TagFolder.Name))
                    {
						FileModelCache.TryRemove(FullPath, out _);

						Name = tagFolder.Name;
						FullName = tagFolder.Name;
						FullPath = $"{TagRoot.FullPath}\\{Name}";

						FileModelCache.TryAdd(FullPath, this);

						RaisePropertyChanged(NameChangedEventArgs);
						RaisePropertyChanged(FullNameChangedEventArgs);
						RaisePropertyChanged(FullPathChangedEventArgs);
					}
                    else if (e.PropertyName == nameof(TagFolder.IconData) || e.PropertyName == nameof(TagFolder.IconColor))
                    {
						smallIcon = null;

						RaisePropertyChanged(SmallIconChangedEventArgs);
						RaisePropertyChanged(MediumIconChangedEventArgs);
						RaisePropertyChanged(LargeIconChangedEventArgs);
						RaisePropertyChanged(ExtraLargeIconChangedEventArgs);
					}
				};
                TagFolder.TaggedFiles.CollectionChanged += (s, e) =>
                {
                    if (Children != null)
                    {
                        switch (e.Action)
                        {
                            case NotifyCollectionChangedAction.Add:
                                foreach (string name in e.NewItems)
                                {
                                    string filePath = App.TagManager.GetTaggedFilePath(name);
                                    if (filePath != null)
										Children.Add(FileModel.Create(filePath));
								}                                
                                break;

                            case NotifyCollectionChangedAction.Remove:
								foreach (string name in e.OldItems)
								{
									string filePath = App.TagManager.GetTaggedFilePath(name);                                    
									if (filePath != null)
                                    {
										FileModel fileModel = Children.FirstOrDefault(x => x.FullPath.OrdinalEquals(filePath));
                                        if (fileModel != null)
                                            Children.Remove(fileModel);
									}
								}
								break;
                        }
					}
                };

				Name = tagFolder.Name;
                FullName = tagFolder.Name;
                FullPath = $"{TagRoot.FullPath}\\{Name}";
               
                DateCreated = TagFolder.DateCreated;
                DateModified = TagFolder.DateModified;
				DateAccessed = DateTime.Now;

				IsRoot = true;
				IsDirectory = true;

                Parent = TagRoot;
                ParentName = TagRoot.Name;
				ParentPath = TagRoot.FullPath;

				FileModelCache.TryAdd(FullPath, this);
			}

			public override ImageSource SmallIcon
			{
				get
				{
                    if (smallIcon == null)
                        smallIcon = FontIconHelper.GetIconImage(TagFolder.IconData, TagFolder.IconColor);

                    return smallIcon;
				}
			}
			private new ImageSource smallIcon;

			public override ImageSource MediumIcon => SmallIcon;

			public override ImageSource LargeIcon => SmallIcon;

			public override ImageSource ExtraLargeIcon => SmallIcon;

			public async override Task EnumerateChildren()
            {
				DateAccessed = DateTime.Now;
				List<FileModel> items = new List<FileModel>();

                await Task.Run(() =>
                {
					foreach (FileSystemInfo fileSystemInfo in App.TagManager.GetTaggedFiles(TagFolder))
						items.Add(FileModel.Create(fileSystemInfo, this));
				});

				Children = new FileModelCollection(items);
				if (items.Count > 0)
					LargestFileSize = items.Max(x => x.Size);
			}
		}

		#endregion
	}
}
