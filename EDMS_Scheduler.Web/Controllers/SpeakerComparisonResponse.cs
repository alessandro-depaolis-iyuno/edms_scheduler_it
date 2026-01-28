using System.Collections.Generic;

namespace EDMS_Scheduler.Web.Controllers
{
    public class SpeakerComparisonResponse
    {
        /// <summary>
        /// List of similarity results for each voice actor
        /// </summary>
        public List<SpeakerSimilarityResult> Results { get; set; }

        /// <summary>
        /// Indicates if the operation was successful
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// Error message if operation failed
        /// </summary>
        public string ErrorMessage { get; set; }
    }

    public class SpeakerSimilarityResult
    {
        /// <summary>
        /// Name of the voice actor (filename without extension)
        /// </summary>
        public string VoiceActorName { get; set; }

        /// <summary>
        /// Overall similarity score (0-1)
        /// </summary>
        public float OverallSimilarity { get; set; }

        /// <summary>
        /// Pitch similarity score (0-1)
        /// </summary>
        public float Pitch { get; set; }

        /// <summary>
        /// Timbre similarity score (0-1)
        /// </summary>
        public float Timbre { get; set; }

        /// <summary>
        /// Tonality similarity score (0-1)
        /// </summary>
        public float Tonality { get; set; }

        /// <summary>
        /// Energy similarity score (0-1)
        /// </summary>
        public float Energy { get; set; }

        /// <summary>
        /// Rhythm similarity score (0-1)
        /// </summary>
        public float Rhythm { get; set; }
    }
}