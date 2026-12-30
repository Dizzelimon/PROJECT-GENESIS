namespace Genesis
{
    public sealed partial class GenesisGame
    {
        // Read after frame.Read clears previous selection and before the F8 preview.
        partial void EnrichPresentation(PresentationFrame frame)
        {
            frame.daysPerYear = W.daysPerYear;
            frame.year = W.YearAt(W.Day);
            frame.dayOfYear = W.Ordinal(W.Day) + 1;
            frame.season = W.Season;
            frame.weatherKey = W.weather.kind.ToString();
            frame.intensity = W.weather.Intensity;
            frame.villageSummary = W.VillageSummary(ru);
            frame.stockLines.AddRange(W.StockLines(ru));

            var p = W.Citizen(frame.selectedId);
            if (p == null) return;
            if (p.motherId > 0) frame.parentIds.Add(p.motherId);
            if (p.fatherId > 0) frame.parentIds.Add(p.fatherId);
            frame.childIds.AddRange(p.childIds);
            frame.partnerId = p.partnerId;
            frame.decisionReason = p.dead ? p.cause : p.decisionReason;
            frame.skillSummary = p.SkillSummary(ru);
        }
    }
}
