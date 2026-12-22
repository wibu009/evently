namespace Evently.Modules.Events.Application.Abstractions.Events;

internal static class DesignSql
{
    public static string LayoutCase(string alias) =>
        $"CASE {alias}.layout WHEN 1 THEN 'Cinematic' WHEN 2 THEN 'Editorial' WHEN 3 THEN 'Split' WHEN 4 THEN 'Classical' WHEN 5 THEN 'Gallery' WHEN 6 THEN 'Brutalist' WHEN 7 THEN 'Stage' ELSE 'Poster' END";

    public static string TypefaceCase(string alias) =>
        $"CASE {alias}.typeface WHEN 1 THEN 'Serif' WHEN 2 THEN 'Mono' WHEN 3 THEN 'Condensed' WHEN 4 THEN 'Imperial' WHEN 5 THEN 'Editorial' WHEN 6 THEN 'AvantGarde' WHEN 7 THEN 'Kinetic' ELSE 'Grotesk' END";

    public static string TextureCase(string alias) =>
        $"CASE {alias}.texture WHEN 1 THEN 'None' WHEN 2 THEN 'Halftone' WHEN 3 THEN 'Grid' WHEN 4 THEN 'Paper' WHEN 5 THEN 'ArtDeco' WHEN 6 THEN 'Aurora' WHEN 7 THEN 'Scanlines' ELSE 'Grain' END";

    public static string SurfaceStyleCase(string alias) =>
        $"CASE {alias}.surface_style WHEN 1 THEN 'Classic' WHEN 2 THEN 'Gallery' WHEN 3 THEN 'Glass' WHEN 4 THEN 'Brutal' ELSE 'Poster' END";

    public static string CornerStyleCase(string alias) =>
        $"CASE {alias}.corner_style WHEN 1 THEN 'Sharp' WHEN 2 THEN 'Soft' WHEN 3 THEN 'Arch' ELSE 'Rounded' END";

    public static string OrnamentStyleCase(string alias) =>
        $"CASE {alias}.ornament_style WHEN 1 THEN 'Filigree' WHEN 2 THEN 'Botanical' WHEN 3 THEN 'Geometric' WHEN 4 THEN 'Stamp' ELSE 'None' END";

    public static string HeadlineStyleCase(string alias) =>
        $"CASE {alias}.headline_style WHEN 1 THEN 'TitleCase' WHEN 2 THEN 'Italic' ELSE 'Uppercase' END";

    public static string EventListStyleCase(string alias) =>
        $"CASE {alias}.event_list_style WHEN 1 THEN 'Lineup' WHEN 2 THEN 'Editorial' ELSE 'Grid' END";
}
