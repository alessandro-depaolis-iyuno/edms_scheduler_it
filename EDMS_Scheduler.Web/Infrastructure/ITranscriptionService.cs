using EDMS_Scheduler.Web.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;

namespace EDMS_Scheduler.Web.Infrastructure
{
    public interface ITranscriptionService
    {
        Task<TranscriptionResult> TranscribeAudioAsync(string audioPath, TranscriptionOptions options = null);
        Task<List<TranscriptionResult>> TranscribeBatchAsync(List<string> audioPaths, IProgress<int> progress = null, TranscriptionOptions options = null);
        Task<List<SearchResult>> SearchInTranscriptionsAsync(string searchText, List<string> audioPaths, float minConfidence = 0.7f);
    }
}