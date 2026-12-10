using UnityEngine;

/// <summary>
/// The decoration that appears on a landmark when it is fully restored.
/// </summary>
public enum RevealOrnament
{
    WingedSunDisc,   // Level 1: gold winged sun above the temple gateway
    GoldenCapstone,  // Level 2: gilded pyramid tip on the obelisk
    RomanInscription // Level 3: "SPQR" plaque on top of the arch
}

/// <summary>
/// Display name, era, history fact and colours for one landmark.
/// </summary>
public class LandmarkInfo
{
    public string Name;
    public string Era;
    public string Fact;
    public Color32 Accent;
    public Color32 EraTint;   // faint colour over the camera view after time travel
    public RevealOrnament Ornament;
}

/// <summary>
/// One place that stores the facts for every level, so the text is easy to find and edit.
/// </summary>
public static class LandmarkLibrary
{
    public static LandmarkInfo ForLevel(int levelIndex)
    {
        switch (levelIndex)
        {
            case 2:
                return new LandmarkInfo
                {
                    Name = "Desert Obelisk",
                    Era = "Ancient Egypt  •  c. 1450 BC",
                    Fact = "Obelisks were carved from a single block of stone. Their pyramid-shaped tips were often covered in gold or electrum to catch the first rays of the sun.",
                    Accent = new Color32(255, 214, 110, 255),
                    EraTint = new Color32(255, 196, 110, 255), // hot desert gold
                    Ornament = RevealOrnament.GoldenCapstone
                };
            case 3:
                return new LandmarkInfo
                {
                    Name = "Roman Archway",
                    Era = "Roman Empire  •  c. AD 100",
                    Fact = "A Roman arch holds itself up by pressing its stones together. The wedge-shaped keystone at the top locks the others in place, which is why many arches still stand after 2,000 years.",
                    Accent = new Color32(214, 92, 72, 255),
                    EraTint = new Color32(235, 150, 110, 255), // warm terracotta
                    Ornament = RevealOrnament.RomanInscription
                };
            default:
                return new LandmarkInfo
                {
                    Name = "Ancient Egyptian Temple",
                    Era = "New Kingdom Egypt  •  c. 1250 BC",
                    Fact = "The two towers of a temple gateway are called pylons. Their shape copies the hieroglyph for 'horizon', so the sun seemed to rise between them.",
                    Accent = new Color32(84, 196, 182, 255),
                    EraTint = new Color32(255, 214, 150, 255), // soft sandy sunlight
                    Ornament = RevealOrnament.WingedSunDisc
                };
        }
    }
}
