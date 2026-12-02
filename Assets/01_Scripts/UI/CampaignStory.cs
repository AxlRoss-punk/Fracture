using Fracture.Contracts;

namespace Fracture.UI
{
    /// <summary>Consultas de historia compartidas por la presentación individual y cooperativa.</summary>
    public static class CampaignStory
    {
        public static string Intro(LevelId level) => CampaignStoryTable.Text(level, StoryTrigger.Entry);
        public static string Transition(LevelId target) => CampaignStoryTable.Text(target, StoryTrigger.Arrival);
        public static string Ending => CampaignStoryTable.Text(LevelId.N3, StoryTrigger.Ending);
        public static string EndingFor(LevelId level) => CampaignStoryTable.Text(level, StoryTrigger.Ending);
    }
}
