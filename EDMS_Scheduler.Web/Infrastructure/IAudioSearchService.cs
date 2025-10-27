using System.Collections.Generic;
using System.Threading.Tasks;

namespace EDMS_Scheduler.Web.Infrastructure
{
    public interface IAudioSearchService
    {
        Task<List<SearchResultModel>> SearchPhraseInProToolsFiles(string folderPath, string phrase, string language = "it");
        byte[] ExtractAudioSegment(string filePath, int startTimeMs, int endTimeMs);
        Task<bool> DownloadModelAsync(string modelPath); // Nuovo metodo da aggiungere
    }

}