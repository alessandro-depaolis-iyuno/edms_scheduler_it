using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace EDMS_Scheduler.Web.Models
{
    public class AudioExtractionViewModel
    {
        public string SessionId { get; set; }
        public int CurrentStep { get; set; }
        public string SourceFolder { get; set; }
        public List<VideoFileInfo> VideoFiles { get; set; }
        public List<AudioExtractionResult> ExtractionResults { get; set; }
        public List<TranscriptionResult> TranscriptionResults { get; set; }
        public SearchParameters SearchParams { get; set; }
        public List<SearchResult> SearchResults { get; set; }

        public AudioExtractionViewModel()
        {
            VideoFiles = new List<VideoFileInfo>();
            ExtractionResults = new List<AudioExtractionResult>();
            TranscriptionResults = new List<TranscriptionResult>();
            SearchResults = new List<SearchResult>();
            SearchParams = new SearchParameters();
        }
    }

    public class VideoFileInfo
    {
        public string FileName { get; set; }
        public string FilePath { get; set; }
        public long FileSize { get; set; }
        public TimeSpan Duration { get; set; }
        public bool IsSelected { get; set; }
    }

    public class AudioExtractionResult
    {
        public string SourceVideoPath { get; set; }
        public string OutputAudioPath { get; set; }
        public bool Success { get; set; }
        public string ErrorMessage { get; set; }
        public DateTime ProcessedAt { get; set; }
        public TimeSpan ProcessingTime { get; set; }
    }

    public class TranscriptionResult
    {
        public string AudioFilePath { get; set; }
        public List<TranscriptionSegment> Segments { get; set; }
        public bool Success { get; set; }
        public string ErrorMessage { get; set; }
        public DateTime ProcessedAt { get; set; }

        public TranscriptionResult()
        {
            Segments = new List<TranscriptionSegment>();
        }
    }

    public class TranscriptionSegment
    {
        public int Id { get; set; }
        public TimeSpan TimeCodeIn { get; set; }
        public TimeSpan TimeCodeOut { get; set; }
        public string Text { get; set; }
        public float Confidence { get; set; }
    }

    public class SearchParameters
    {
        [Required(ErrorMessage = "Inserire il testo da cercare")]
        public string SearchText { get; set; }
        public List<string> TargetAudioFiles { get; set; }
        public float MinConfidence { get; set; } = 0.7f;

        public SearchParameters()
        {
            TargetAudioFiles = new List<string>();
        }
    }

    public class SearchResult
    {
        public string AudioFilePath { get; set; }
        public List<MatchedSegment> Matches { get; set; }

        public SearchResult()
        {
            Matches = new List<MatchedSegment>();
        }
    }

    public class MatchedSegment
    {
        public TimeSpan TimeCodeIn { get; set; }
        public TimeSpan TimeCodeOut { get; set; }
        public string Text { get; set; }
        public float Similarity { get; set; }
    }
}