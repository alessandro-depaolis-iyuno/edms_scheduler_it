using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace EDMS_Scheduler.Web.Infrastructure
{
    public class DriveInfo
    {
        public string Name { get; set; }
        public string Path { get; set; }
        public string Type { get; set; }
        public long TotalSize { get; set; }
        public long FreeSpace { get; set; }
        public DateTime LastModified { get; set; }
    }

    // Rinomina la classe per evitare conflitti
    public class DirectoryInfoItem
    {
        public string Name { get; set; }
        public string Path { get; set; }
        public System.DateTime LastModified { get; set; }
    }

    public class FileInfoItem
    {
        public string Name { get; set; }
        public string Path { get; set; }
        public long Size { get; set; }
        public System.DateTime LastModified { get; set; }
        public string Extension { get; set; }
    }

    public class FolderContent
    {
        public string Path { get; set; }
        public List<DirectoryInfoItem> Directories { get; set; } = new List<DirectoryInfoItem>();
        public List<FileInfoItem> Files { get; set; } = new List<FileInfoItem>();
    }

}