using System.Collections.Generic;
using Horizon.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Horizon.Game
{
    /// <summary>
    /// All fifty levels with what each one brings. The pictures are laid out once by the build, because the ladder
    /// is the same for everybody; what this does is light up the part that has been climbed.
    /// </summary>
    public sealed class LadderScreen : MonoBehaviour
    {
        [SerializeField] private Image[] rows = new Image[0];
        [SerializeField] private CanvasGroup[] groups = new CanvasGroup[0];
        [SerializeField] private Text[] states = new Text[0];
        [SerializeField] private Text[] names = new Text[0];
        [SerializeField] private int[] nameLevel = new int[0];
        [SerializeField] private int[] nameRung = new int[0];
        [SerializeField] private ScrollRect list;
        [SerializeField] private Color reached = Color.white;
        [SerializeField] private Color ahead = Color.white;
        [SerializeField] private Color current = Color.white;

        public void SetParts(
            Image[] newRows, CanvasGroup[] newGroups, Text[] newStates, Text[] newNames, int[] levels, int[] rungs,
            ScrollRect newList, Color isReached, Color isAhead, Color isCurrent)
        {
            rows = newRows;
            groups = newGroups;
            states = newStates;
            names = newNames;
            nameLevel = levels;
            nameRung = rungs;
            list = newList;
            reached = isReached;
            ahead = isAhead;
            current = isCurrent;
        }

        private void OnEnable() => Show();

        public void Show()
        {
            CareerState state = CareerBook.State;
            int level = state.Level;
            for (int i = 0; i < rows.Length; i++)
            {
                int rung = i + 1;
                rows[i].color = rung == level + 1 ? current : rung <= level ? reached : ahead;
                groups[i].alpha = rung <= level + 1 ? 1f : 0.62f;
                states[i].text = rung <= level ? UiText.Of("Reached")
                    : string.Format(UiText.Of("{0} to go"), CareerBook.Money(LevelCurve.TotalAt(rung) - state.Reputation));
            }

            List<Rung> rungs = null;
            int of = -1;
            for (int i = 0; i < names.Length; i++)
            {
                if (of != nameLevel[i])
                {
                    of = nameLevel[i];
                    rungs = CareerRules.RungsAt(of);
                }

                names[i].text = NameOf(rungs[nameRung[i]]);
            }

            if (list != null)
            {
                Canvas.ForceUpdateCanvases();
                list.verticalNormalizedPosition = 1f - Mathf.Clamp01((level - 2f) / Mathf.Max(1f, rows.Length - 6f));
            }
        }

        public static string NameOf(Rung rung)
        {
            switch (rung.Kind)
            {
                case RungKind.Chapter:
                    return string.Format(UiText.Of("Chapter: {0}"), UiText.Of(ChapterTable.All[rung.Index - 1].Name));
                case RungKind.Car:
                    return UiText.Of(CarCatalog.All[rung.Index].Name);
                case RungKind.Part:
                    return UiText.Of(PartCatalog.Names[rung.Index]) + ": " + UiText.Of(PartCatalog.StageNames[rung.Second]);
                case RungKind.Look:
                    return UiText.Of(LookCatalog.Names[rung.Index]) + " " + rung.Second;
                case RungKind.Paint:
                    return UiText.Of("New paint");
                case RungKind.Rim:
                    return UiText.Of("New wheels");
                case RungKind.Colour:
                    return UiText.Of("Mix your own colour");
                default:
                    return string.Format(UiText.Of("{0} credits"), CareerBook.Money(rung.Index));
            }
        }
    }
}
