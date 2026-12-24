using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Speech.Synthesis;
using System.Threading.Tasks;
using System.Windows.Interop;
using Screen = System.Windows.Forms.Screen;

namespace RSTGameTranslation.Learning
{
    /// <summary>
    /// The one key of the learning mode: freeze the screen and show the original texts, add the
    /// translation, go back to the game. Only reads the screen, never touches the game.
    /// </summary>
    public sealed class LearningController
    {
        public const string HotkeyFunction = "Learning";

        public static LearningController Instance { get; } = new();

        private readonly Lazy<List<LearningPack>> _packs = new(() => LearningPack.LoadAll(
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Learning", "Packs")));

        private LearningWindow? _window;
        private LearningError _error;
        private LearningNotice _notice;
        private LearningPack? _pack;
        private string _source = "", _target = "";
        private bool _reading;
        private SpeechSynthesizer? _speech;
        private string _voiceLanguage = "";

        /// <summary>Handles one press of the key. Call on the UI thread.</summary>
        public async Task NextStepAsync()
        {
            if (_window == null)
            {
                await OpenAsync();
            }
            else if (!_window.AllRevealed && _error == LearningError.None)
            {
                _window.RevealAll(); // while still reading, the translation shows as soon as it is ready
                UpdateHint();
            }
            else
            {
                _window.Close();
            }
        }

        private async Task OpenAsync()
        {
            IntPtr game = GetForegroundWindow();
            Rectangle bounds = Screen.FromHandle(game).Bounds;
            GetWindowThreadProcessId(game, out uint processId);
            _pack = FindPack(processId);
            LoadLanguages();

            using var image = new Bitmap(bounds.Width, bounds.Height);
            using (Graphics graphics = Graphics.FromImage(image))
                graphics.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);

            var window = new LearningWindow(image, bounds, LanguageCatalog.IsRightToLeft(_target));
            _window = window;
            _error = LearningError.None;
            _notice = LearningNotice.None;
            _reading = true;
            window.BlockClicked += block => Speak(block.Text);
            window.Closed += (s, e) =>
            {
                _window = null;
                _speech?.SpeakAsyncCancelAll();
                SetForegroundWindow(game);
            };
            UpdateHint();
            window.Show();
            BringToFront(new WindowInteropHelper(window).Handle, game);

            LearningResult result = await LearningReader.ReadAsync(image, _pack, _source, _target);
            if (_window != window)
                return; // closed in the meantime
            _reading = false;
            _error = result.Error;
            _notice = result.Notice;
            window.ShowBlocks(result.Blocks);
            UpdateHint();
        }

        // The learned language and the language of the translation are the ones chosen in the main window
        private void LoadLanguages()
        {
            string source = ConfigManager.Instance.GetSourceLanguage();
            _source = LanguageCatalog.IsAuto(source) ? "en" : source;
            _target = ConfigManager.Instance.GetTargetLanguage();
            if (_voiceLanguage != _source)
            {
                _speech?.Dispose(); // the voice belongs to the previous language
                _speech = null;
            }
        }

        private LearningPack? FindPack(uint processId)
        {
            try
            {
                using Process process = Process.GetProcessById((int)processId);
                return _packs.Value.FirstOrDefault(p => p.MatchesProcess(process.ProcessName));
            }
            catch (ArgumentException)
            {
                return null; // the process has just ended
            }
        }

        private void UpdateHint()
        {
            if (_window == null)
                return;
            string key = _reading ? "Learning_Reading"
                : _error != LearningError.None ? $"Learning_Error_{_error}"
                : _window.AllRevealed ? "Learning_HintTranslated"
                : "Learning_HintOriginal";
            string hotkey = KeyboardShortcuts.FormatForDisplay(ConfigManager.Instance.GetHotKey(HotkeyFunction));
            string hint = string.Format(LocalizationManager.Instance[key], hotkey, LanguageDisplay.GetDisplayName(_source));
            if (_error == LearningError.None && _notice != LearningNotice.None)
                hint += "\n" + FormatNotice();
            _window.SetHint(hint);
        }

        private string FormatNotice()
        {
            string text = LocalizationManager.Instance[$"Learning_Notice_{_notice}"];
            if (_notice == LearningNotice.CommunityFilesMissing && _pack?.FindTranslation(_source, _target) is { } community)
                return string.Format(text, community.Url, _pack.GetFilesFolder(community));
            return string.Format(text, LanguageDisplay.GetDisplayName(_source), LanguageDisplay.GetDisplayName(_target));
        }

        private void ShowNoVoice() => _window?.SetHint(
            string.Format(LocalizationManager.Instance["Learning_NoVoice"], LanguageDisplay.GetDisplayName(_source)));

        private void Speak(string text)
        {
            try
            {
                if (_speech == null)
                {
                    var speech = new SpeechSynthesizer { Rate = -2 }; // slower, for beginners
                    VoiceInfo? voice = speech.GetInstalledVoices()
                        .Where(v => v.Enabled && v.VoiceInfo.Culture.TwoLetterISOLanguageName == LanguageCatalog.ToIsoCode(_source))
                        .Select(v => v.VoiceInfo).FirstOrDefault();
                    if (voice == null)
                    {
                        speech.Dispose();
                        ShowNoVoice();
                        return;
                    }
                    speech.SelectVoice(voice.Name);
                    _speech = speech;
                    _voiceLanguage = _source;
                }
                _speech.SpeakAsyncCancelAll();
                _speech.SpeakAsync(text);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Learning] Speech failed: {ex.Message}");
                ShowNoVoice();
            }
        }

        /// <summary>
        /// Developer check without a game: reads a screenshot and saves both steps as
        /// &lt;output&gt;-1.png and &lt;output&gt;-2.png. rst.exe --learning-render image pack output
        /// </summary>
        public async Task RenderAsync(string imagePath, string packId, string output)
        {
            using var image = new Bitmap(imagePath);
            _pack = _packs.Value.FirstOrDefault(p => p.Id == packId);
            LoadLanguages();
            var timer = Stopwatch.StartNew();
            LearningResult result = await LearningReader.ReadAsync(image, _pack, _source, _target);
            long elapsed = timer.ElapsedMilliseconds;

            _window = new LearningWindow(image, new Rectangle(Point.Empty, image.Size), LanguageCatalog.IsRightToLeft(_target));
            _error = result.Error;
            _notice = result.Notice;
            _window.ShowBlocks(result.Blocks);
            UpdateHint();
            _window.SavePng(output + "-1.png");
            _window.RevealAll();
            UpdateHint();
            _window.SavePng(output + "-2.png");
            File.WriteAllLines(output + ".txt", result.Blocks
                .Select(b => $"{b.Origin}\t{b.Text}\t{b.Translation}")
                .Prepend($"{elapsed} ms, {_source}->{_target}, {result.Error}, {result.Notice}"));
        }

        // A background process may not take the foreground; sharing input with the game's thread allows it
        private static void BringToFront(IntPtr window, IntPtr game)
        {
            uint gameThread = GetWindowThreadProcessId(game, out _);
            uint thisThread = GetCurrentThreadId();
            bool attached = gameThread != 0 && gameThread != thisThread && AttachThreadInput(thisThread, gameThread, true);
            SetForegroundWindow(window);
            if (attached)
                AttachThreadInput(thisThread, gameThread, false);
        }

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr window);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

        [DllImport("user32.dll")]
        private static extern bool AttachThreadInput(uint attach, uint attachTo, bool on);

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentThreadId();
    }
}
