using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VRScienceLab.Module2
{
    /// <summary>
    /// "Current status" section of the laboratory information board: one line per piece of
    /// equipment with its state and reading, and a coloured status dot.
    /// The panel only reads the public state of the equipment; it changes nothing.
    /// Lines whose equipment is not assigned show "NOT AVAILABLE".
    /// </summary>
    [AddComponentMenu("VR Science Lab/Module 2/UI/Lab Status Panel")]
    public class LabStatusPanel : MonoBehaviour
    {
        /// <summary>Order of the status lines.</summary>
        public enum Line
        {
            DigitalScale = 0,
            Heater = 1,
            Timer = 2,
            Thermometer = 3,
            Cabinet = 4,
            Robot = 5,
        }

        /// <summary>Number of status lines.</summary>
        public const int LineCount = 6;

        [Header("Equipment")]
        [SerializeField] private DigitalScale digitalScale;
        [SerializeField] private HotPlate hotPlate;
        [SerializeField] private StopwatchTimer stopwatch;
        [SerializeField] private Thermometer thermometer;
        [SerializeField] private LaboratoryCabinet cabinet;
        [SerializeField] private LabAssistantRobot robot;

        [Header("Display (one entry per line, in the order of the Line enum)")]
        [SerializeField] private TMP_Text[] valueTexts = new TMP_Text[0];
        [SerializeField, Tooltip("Status dots tinted idle / active / attention.")]
        private Graphic[] statusDots = new Graphic[0];

        [SerializeField] private Color idleColor = new Color(0.60f, 0.65f, 0.70f, 1f);
        [SerializeField] private Color activeColor = new Color(0.09f, 0.72f, 0.83f, 1f);
        [SerializeField] private Color attentionColor = new Color(0.91f, 0.60f, 0.10f, 1f);

        [SerializeField, Min(0.05f), Tooltip("Seconds between two refreshes.")]
        private float refreshInterval = 0.25f;

        private readonly StringBuilder builder = new StringBuilder(48);
        private readonly string[] shown = new string[LineCount];
        private readonly int[] levels = new int[LineCount];
        private float timer;

        private void OnEnable()
        {
            for (int i = 0; i < LineCount; i++)
            {
                shown[i] = null;
                levels[i] = -1;
            }

            Refresh();
        }

        private void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            Refresh();
        }

        /// <summary>Text currently shown on a line (for tests and other displays).</summary>
        public string GetLineText(Line line)
        {
            return shown[(int)line] ?? string.Empty;
        }

        /// <summary>0 = idle, 1 = active, 2 = attention.</summary>
        public int GetLineLevel(Line line)
        {
            return levels[(int)line];
        }

        /// <summary>Rewrites every line from the current state of the equipment.</summary>
        public void Refresh()
        {
            timer = refreshInterval;

            // Digital scale: OFF, or the state and the mass on the pan.
            builder.Length = 0;
            int level = 0;
            if (digitalScale == null) builder.Append("NOT AVAILABLE");
            else if (!digitalScale.IsOn) builder.Append("OFF");
            else
            {
                builder.Append("ON   ").Append(digitalScale.ValueDisplayText ?? string.Empty);
                level = 1;
            }

            Show(Line.DigitalScale, level);

            // Heater: the temperature is always shown, a hot surface matters even when switched off.
            builder.Length = 0;
            level = 0;
            if (hotPlate == null) builder.Append("NOT AVAILABLE");
            else
            {
                bool hot = hotPlate.CurrentTemperature > hotPlate.InitialTemperature + 0.05f;
                switch (hotPlate.State)
                {
                    case HotPlateState.Heating:
                        builder.Append("HEATING");
                        level = 2;
                        break;
                    case HotPlateState.MaxTemperatureReached:
                        builder.Append("MAX");
                        level = 2;
                        break;
                    default:
                        builder.Append(hot ? "COOLING" : "OFF");
                        level = hot ? 2 : 0;
                        break;
                }

                builder.Append("   ").Append(hotPlate.ValueDisplayText ?? string.Empty);
            }

            Show(Line.Heater, level);

            // Timer.
            builder.Length = 0;
            level = 0;
            if (stopwatch == null) builder.Append("NOT AVAILABLE");
            else
            {
                builder.Append(stopwatch.CurrentStateName);
                if (stopwatch.State != StopwatchState.Idle) builder.Append("   ").Append(stopwatch.ValueDisplayText ?? string.Empty);
                if (stopwatch.IsRunning) level = 1;
            }

            Show(Line.Timer, level);

            // Thermometer.
            builder.Length = 0;
            level = 0;
            if (thermometer == null) builder.Append("NOT AVAILABLE");
            else if (!thermometer.IsOn) builder.Append("OFF");
            else if (!thermometer.HasSample)
            {
                builder.Append("NO SAMPLE");
                level = 1;
            }
            else
            {
                builder.Append("READING   ").Append(thermometer.ValueDisplayText ?? string.Empty);
                level = 1;
            }

            Show(Line.Thermometer, level);

            // Storage cabinet.
            builder.Length = 0;
            level = 0;
            if (cabinet == null) builder.Append("NOT AVAILABLE");
            else
            {
                builder.Append(cabinet.IsOpen ? "OPEN" : "CLOSED").Append("   ").Append(cabinet.StoredCount).Append(" / ").Append(cabinet.TotalCount);
                if (cabinet.IsOpen) level = 1;
            }

            Show(Line.Cabinet, level);

            // Assistant robot.
            builder.Length = 0;
            level = 0;
            if (robot == null) builder.Append("NOT AVAILABLE");
            else
            {
                switch (robot.State)
                {
                    case RobotState.Moving:
                        builder.Append("MOVING");
                        level = 1;
                        break;
                    case RobotState.Paused:
                        builder.Append("STOPPED");
                        level = 2;
                        break;
                    case RobotState.Arrived:
                        builder.Append("ARRIVED");
                        break;
                    case RobotState.Blocked:
                        builder.Append("BLOCKED");
                        level = 2;
                        break;
                    default:
                        builder.Append("READY");
                        break;
                }

                if (robot.IsTouring) builder.Append("   TOUR");
            }

            Show(Line.Robot, level);
        }

        // Writes the builder content to a line, only when the text or the level changed.
        private void Show(Line line, int level)
        {
            int index = (int)line;
            bool sameText = shown[index] != null && shown[index].Length == builder.Length && Matches(shown[index]);
            if (!sameText)
            {
                shown[index] = builder.ToString();
                if (index < valueTexts.Length && valueTexts[index] != null) valueTexts[index].SetText(shown[index]);
            }

            if (levels[index] == level) return;
            levels[index] = level;
            if (index < statusDots.Length && statusDots[index] != null)
            {
                statusDots[index].color = level == 2 ? attentionColor : (level == 1 ? activeColor : idleColor);
            }
        }

        // Compares the builder with a string without allocating.
        private bool Matches(string text)
        {
            for (int i = 0; i < text.Length; i++)
            {
                if (builder[i] != text[i]) return false;
            }

            return true;
        }
    }
}
