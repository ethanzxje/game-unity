namespace MyVrGame.Story
{
    /// <summary>One timed event of a <see cref="CueTimeline"/>: time in s, id from <see cref="ChapterTimelines"/>.</summary>
    public readonly struct Cue
    {
        public readonly float Time;
        public readonly int Id;

        public Cue(float time, int id)
        {
            Time = time;
            Id = id;
        }
    }
}
