using System.Collections.Generic;
using UnityEngine;

namespace Horizon.Game
{
    public enum UiLanguage
    {
        English = 0,
        German = 1,
    }

    /// <summary>
    /// Every word on the canvas, in both languages.
    ///
    /// <para>The key is the English text itself. A label therefore says what it says in the code that builds
    /// it, and a sentence nobody has translated yet comes out in English rather than as a key. What the
    /// build found without an entry is printed by <c>MenuUiSetup</c>.</para>
    /// </summary>
    public static class UiText
    {
        public static UiLanguage Current { get; private set; } = UiLanguage.English;

        public static void Use(UiLanguage language)
        {
            Current = language;
        }

        public static UiLanguage OfDevice()
        {
            return Application.systemLanguage == SystemLanguage.German ? UiLanguage.German : UiLanguage.English;
        }

        public static bool Has(string english) => !string.IsNullOrEmpty(english) && German.ContainsKey(english);

        public static string Of(string english)
        {
            if (Current == UiLanguage.German && english != null && German.TryGetValue(english, out string german))
            {
                return german;
            }

            return english;
        }

        private static readonly Dictionary<string, string> German = new Dictionary<string, string>
        {
            // The first page
            { "Drive", "Losfahren" },
            { "Garage", "Garage" },
            { "Where to", "Wohin" },
            { "Time and weather", "Zeit und Wetter" },
            { "Settings", "Einstellungen" },
            { "Together", "Gemeinsam" },
            { "Journey", "Reise" },
            { "Version {0}", "Version {0}" },
            { "Update to {0}", "Update auf {0}" },
            { "Back", "Zurück" },
            { "Done", "Fertig" },

            // Garage
            { "GARAGE", "GARAGE" },
            { "Car", "Auto" },
            { "Paint", "Lack" },
            { "Wheels", "Felgen" },
            { "Power", "Leistung" },
            { "Top speed", "Spitze" },
            { "Weight", "Gewicht" },
            { "Pull", "Durchzug" },
            { "{0} hp", "{0} PS" },
            { "Rear-wheel drive", "Heckantrieb" },
            { "Front-wheel drive", "Frontantrieb" },
            { "All-wheel drive", "Allrad" },
            { "{0} gears", "{0} Gänge" },
            { "turbo", "Turbo" },
            { "Drag to turn the car", "Ziehen dreht das Auto" },
            { "Original", "Original" },
            { "Five-spoke", "Fünfspeiche" },
            { "Star", "Stern" },
            { "Six-spoke", "Sechsspeiche" },
            { "Ten-spoke", "Zehnspeiche" },
            { "Turbine", "Turbine" },
            { "Mesh", "Kreuzspeiche" },
            { "Disc", "Scheibe" },
            { "Steel", "Stahl" },
            { "Off-road", "Gelände" },
            { "Fastback", "Fastback" },
            { "Estate", "Kombi" },
            { "Van", "Van" },
            { "Pickup", "Pickup" },
            { "Hatchback", "Kompaktwagen" },
            { "Coupe", "Coupé" },
            { "Liftback", "Liftback" },
            { "Saloon", "Limousine" },
            { "Notchback", "Stufenheck" },
            { "Offroader", "Geländewagen" },

            // Paints
            { "Ember", "Glut" },
            { "Midnight", "Mitternacht" },
            { "Racing Green", "Renngrün" },
            { "Chalk", "Kreide" },
            { "Sunflower", "Sonnenblume" },
            { "Signal Red", "Signalrot" },
            { "Ice Blue", "Eisblau" },
            { "Graphite", "Graphit" },
            { "Cobalt", "Kobalt" },
            { "Sage", "Salbei" },
            { "Plum", "Pflaume" },
            { "Champagne", "Champagner" },
            { "Ember & Chalk", "Glut & Kreide" },
            { "Ice & Chalk", "Eis & Kreide" },
            { "Sage & Chalk", "Salbei & Kreide" },
            { "Cobalt & Chalk", "Kobalt & Kreide" },
            { "Sunflower & Black", "Sonnenblume & Schwarz" },
            { "Red & Black", "Rot & Schwarz" },
            { "Green & Sand", "Grün & Sand" },
            { "Plum & Sand", "Pflaume & Sand" },

            // Trip
            { "WHERE TO", "WOHIN" },
            { "Start at", "Startort" },
            { "Time of day", "Uhrzeit" },
            { "Weather", "Wetter" },
            { "Games nearby", "Spiele in der Nähe" },
            { "In this room", "In diesem Raum" },
            { "Weather: the host decides", "Wetter: der Gastgeber entscheidet" },
            { "Clear", "Klar" },
            { "Hazy", "Diesig" },
            { "Overcast", "Bedeckt" },
            { "Rain", "Regen" },
            { "Morning", "Morgen" },
            { "Noon", "Mittag" },
            { "Evening", "Abend" },
            { "Night", "Nacht" },

            // Settings
            { "SETTINGS", "EINSTELLUNGEN" },
            { "Controls", "Steuerung" },
            { "Display", "Anzeige" },
            { "Sound", "Ton" },
            { "Steering", "Lenkung" },
            { "Throttle", "Gas" },
            { "Steering sensitivity", "Lenkempfindlichkeit" },
            { "Drift help", "Drifthilfe" },
            { "Recalibrate tilt", "Neigung neu einstellen" },
            { "Left-handed", "Linkshänder" },
            { "Move the controls", "Bedienung verschieben" },
            { "Quiet instruments", "Ruhige Anzeigen" },
            { "Picture quality", "Bildqualität" },
            { "Language", "Sprache" },
            { "English", "Deutsch" },
            { "Driving hints", "Fahrhinweise" },
            { "Show again", "Noch einmal" },
            { "Low", "Niedrig" },
            { "Balanced", "Ausgewogen" },
            { "High", "Hoch" },
            { "Overall", "Gesamt" },
            { "Menu", "Menü" },
            { "Vibration", "Vibration" },
            { "on", "an" },
            { "off", "aus" },
            { "Tilt to steer", "Handy neigen" },
            { "Keyboard / gamepad", "Tastatur / Gamepad" },
            { "Steering wheel", "Lenkrad" },
            { "Left / right buttons", "Pfeiltasten" },
            { "Throttle slider", "Gasregler" },
            { "Pedals", "Pedale" },
            { "Automatic throttle", "Automatisches Gas" },

            // Pause
            { "PAUSED", "PAUSE" },
            { "Resume", "Weiterfahren" },
            { "Map", "Karte" },
            { "Photo", "Foto" },
            { "Put the car back on the road", "Auto auf die Straße setzen" },

            // Layout
            { "Drag a control to where you want it", "Ziehe die Bedienung dorthin, wo du sie haben willst" },
            { "Smaller", "Kleiner" },
            { "Larger", "Größer" },
            { "Reset", "Zurücksetzen" },

            // Photo
            { "PHOTO", "FOTO" },
            { "Distance", "Abstand" },
            { "Height", "Höhe" },
            { "Lens", "Brennweite" },
            { "Hour", "Uhrzeit" },
            { "Take the picture", "Foto aufnehmen" },
            { "Saved {0}", "Gespeichert: {0}" },

            // Journey
            { "JOURNEY", "REISE" },
            { "BEST LAP", "BESTE RUNDE" },
            { "DRIVEN", "GEFAHREN" },
            { "{0} OF {1} REACHED", "{0} VON {1} ERREICHT" },

            // Map
            { "All", "Alles" },
            { "Me", "Ich" },
            { "MAP KEY", "LEGENDE" },
            { "MOTORWAY", "AUTOBAHN" },
            { "ROAD", "STRASSE" },
            { "CIRCUIT", "RUNDSTRECKE" },
            { "TOWN STREET", "STADTSTRASSE" },
            { "WATER", "WASSER" },
            { "BUILT UP", "ORT" },
            { "START PLACE", "STARTORT" },
            { "FUEL", "TANKSTELLE" },
            { "VIEWPOINT", "AUSSICHTSPUNKT" },
            { "TUNNEL, BRIDGE", "TUNNEL, BRÜCKE" },
            { "YOU", "DU" },
            { "FRIENDS", "FREUNDE" },
            { "DESTINATION", "ZIEL" },
            { "Tap a place to drive there", "Tippe auf einen Ort, um ihn als Ziel zu setzen" },
            { "Remove destination", "Ziel entfernen" },
            { "a road", "Straße" },
            { "The Pass", "Passstraße" },
            { "Westmeer", "Westmeer" },
            { "Autobahn", "Autobahn" },

            // Update
            { "UPDATE", "UPDATE" },
            { "Checking for updates...", "Suche nach Updates ..." },
            { "Download", "Herunterladen" },
            { "Download {0} ({1} MB)", "{0} herunterladen ({1} MB)" },
            { "Version {0} is available.\nYou are running {1}.", "Version {0} ist verfügbar.\nInstalliert ist {1}." },
            { "Version {0} is the newest release.", "Version {0} ist die neueste." },
            { "You are running {0}.\nGitHub could not be reached.", "Installiert ist {0}.\nGitHub ist nicht erreichbar." },

            // Together
            { "PLAY TOGETHER", "GEMEINSAM FAHREN" },
            { "ROOM", "RAUM" },
            { "Host a game", "Spiel eröffnen" },
            { "Join", "Beitreten" },
            { "Leave the game", "Spiel verlassen" },
            { "Your name", "Dein Name" },
            { "or type an address", "oder Adresse eingeben" },
            { "Host a game, or join one.", "Eröffne ein Spiel oder tritt einem bei." },
            { "Not in a game.", "Kein Spiel." },
            { "Tap a game to join it.", "Tippe auf ein Spiel, um beizutreten." },
            { "Looking for games on this network.\nBoth devices have to be on the same Wi-Fi.",
              "Suche Spiele in diesem Netz.\nBeide Geräte müssen im selben WLAN sein." },
            { "That game is running a different version of Horizon.\nBoth of you need the same build.",
              "Dort läuft eine andere Version von Horizon.\nIhr braucht beide dieselbe." },
            { "That game speaks a different protocol.", "Dort läuft eine unpassende Version." },
            { "That game is full.", "Das Spiel ist voll." },
            { "different version", "andere Version" },
            { "hosting", "Gastgeber" },
            { "you", "du" },
            { "Hosting.  {0} of {1}.", "Eröffnet.  {0} von {1}." },
            { "Hosting at {0}.  {1} of {2}.", "Eröffnet unter {0}.  {1} von {2}." },
            { "In a game.  {0} of {1}.", "Im Spiel.  {0} von {1}." },
            { "Nothing is answering at that address.\nCheck the number, and that both devices are on the same Wi-Fi.",
              "Unter dieser Adresse antwortet niemand.\nPrüfe die Zahl und ob beide Geräte im selben WLAN sind." },
            { "Joining...", "Trete bei ..." },

            // While driving
            { "Out of fuel. Use the pause menu to get back on the road.",
              "Tank leer. Im Pausenmenü kommst du zurück auf die Straße." },
            { "Tank full", "Tank voll" },
            { "Refuelling…", "Es wird getankt …" },
            { "Stop to refuel", "Zum Tanken anhalten" },
            { "Pull up to a pump", "Fahre an eine Zapfsäule" },
            { "{0}: a new view", "{0}: neue Aussicht" },
            { "Low fuel. {0}, {1} km ahead", "Wenig Sprit. {0}, {1} km voraus" },
            { "Low fuel. {0}, {1} km behind", "Wenig Sprit. {0}, {1} km zurück" },
            { "You have arrived", "Du bist am Ziel" },
            { "LAP", "RUNDE" },
            { "LAST", "LETZTE" },
            { "BEST", "BESTE" },
            { "GATES", "TORE" },

            // Hints
            { "Skip", "Überspringen" },
            { "Turn the wheel with your thumb to steer.", "Drehe das Lenkrad mit dem Daumen." },
            { "Hold an arrow to steer.", "Halte einen Pfeil, um zu lenken." },
            { "Tilt the phone to steer.", "Neige das Handy, um zu lenken." },
            { "Steer with A and D, or the left stick.", "Lenke mit A und D oder dem linken Stick." },
            { "Hold the throttle and drive off.", "Halte das Gas und fahr los." },
            { "Push the slider up to drive off.", "Schiebe den Regler hoch und fahr los." },
            { "The car drives off by itself. Just steer.", "Das Auto fährt von allein. Du lenkst nur." },
            { "Hold W, or the right trigger, to drive off.", "Halte W oder den rechten Trigger und fahr los." },
            { "Brake with the pedal beside it. Standing still, it is reverse.",
              "Daneben ist die Bremse. Im Stand ist sie der Rückwärtsgang." },
            { "Pull the slider down to brake. Standing still, it is reverse.",
              "Regler runter heißt bremsen. Im Stand ist es der Rückwärtsgang." },
            { "Brake with the pedal. Standing still, it is reverse.",
              "Bremse mit dem Pedal. Im Stand ist es der Rückwärtsgang." },
            { "Brake with S, or the left trigger. Standing still, it is reverse.",
              "Bremse mit S oder dem linken Trigger. Im Stand ist es der Rückwärtsgang." },
            { "The lever is the handbrake. It lets the back slide round a bend.",
              "Der Hebel ist die Handbremse. Damit rutscht das Heck um die Kurve." },
            { "Space is the handbrake. It lets the back slide round a bend.",
              "Leertaste ist die Handbremse. Damit rutscht das Heck um die Kurve." },
            { "The camera button changes the view.", "Die Kamerataste wechselt die Ansicht." },
            { "Tap the small map, then a place, and it shows you the way.",
              "Tippe auf die kleine Karte und dann auf einen Ort. Sie zeigt dir die Richtung." },
            { "There is no goal and no clock. Enjoy the drive.", "Kein Ziel, keine Uhr. Gute Fahrt." },
        };
    }
}
