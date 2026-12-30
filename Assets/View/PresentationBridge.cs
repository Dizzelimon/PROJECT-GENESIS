using System.Collections.Generic;

namespace Genesis
{
    // One borrowed snapshot per observer. No references retained by the simulation.
    public sealed class PresentationFrame
    {
        public int selectedId, season, year, dayOfYear, daysPerYear;
        public string weatherKey;
        public float intensity;
        public Dictionary<int, int> ageYears = new Dictionary<int, int>();
        public List<int> parentIds = new List<int>(), childIds = new List<int>();
        public int partnerId;
        public string decisionReason, skillSummary, villageSummary;
        public List<string> stockLines = new List<string>();

        public void Read(World world, int id)
        {
            selectedId = id;
            daysPerYear = 360;
            year = 100 + world.Day / daysPerYear;
            dayOfYear = world.Day % daysPerYear + 1;
            season = (dayOfYear - 1) / 90;
            weatherKey = "Clear";
            intensity = 0;
            ageYears.Clear();
            foreach (var p in world.people)
                ageYears[p.id] = p.Age(world.Day);
            parentIds.Clear();
            childIds.Clear();
            partnerId = 0;
            decisionReason = skillSummary = villageSummary = "";
            stockLines.Clear();
        }
    }

    public sealed partial class GenesisGame
    {
        readonly PresentationFrame frame = new PresentationFrame();
        static readonly string[] weather = { "Clear", "Rain", "Snow", "Fog", "Storm" };
        int preview = -1;
        void SetPreview(int index)
        {
            preview = index;
            RefreshPresentation(true);
        }
        int snapshotMinute = -1;
        float refreshAfter;
        partial void EnrichPresentation(PresentationFrame frame);

        void RefreshPresentation(bool force = false) => ReadPresentation(ObserverTime, force);
        void ReadPresentation(float now, bool force)
        {
            if (!force && frame.selectedId == selected &&
                (snapshotMinute == W.minute || speed >= 10 && now < refreshAfter && !paused))
                return;
            frame.Read(W, selected);
            EnrichPresentation(frame);
            if (preview >= 0)
            {
                frame.weatherKey = weather[preview];
                frame.intensity = preview == 0 ? 0 : .9f;
                frame.season = preview == 2 ? 3 : preview == 3 ? 2 : preview == 1 ? 0 : 1;
            }
            snapshotMinute = W.minute;
            refreshAfter = now + .1f;
        }
    }
}
