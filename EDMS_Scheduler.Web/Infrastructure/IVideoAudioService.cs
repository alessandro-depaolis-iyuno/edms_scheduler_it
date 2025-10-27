using EDMS_Scheduler.Web.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;

namespace EDMS_Scheduler.Web.Infrastructure
{
    public interface IVideoAudioService
    {
        Task<List<VideoFileInfo>> GetVideoFilesAsync(string folderPath);
        Task<AudioExtractionResult> ExtractAudioAsync(string videoPath, string outputFolder);
        Task<List<AudioExtractionResult>> ExtractAudioBatchAsync(List<string> videoPaths, string outputFolder, IProgress<int> progress = null);
    }
}