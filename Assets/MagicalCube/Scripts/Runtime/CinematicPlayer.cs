using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace MagicalCube
{
    /// <summary>
    /// Start / replay / quit flow of the standalone build. The menus sit on the untouched 3D viewport:
    /// a play button on the default cube before the film, a replay button once it has faded out.
    /// Keys: Space or Enter = play, R = replay, Esc = quit.
    /// </summary>
    public class CinematicPlayer : MonoBehaviour
    {
        public enum State
        {
            Menu,
            Playing,
            Finished
        }

        [Header("Timeline")]
        public PlayableDirector director;
        [Tooltip("Timeline frame shown behind both menus.")]
        public double menuPreviewTime = 3.0;

        [Header("UI")]
        public CanvasGroup startMenu;
        public CanvasGroup endMenu;
        public CanvasGroup letterbox;
        public Button playButton;
        public Button replayButton;
        public Button quitButton;
        public Button endQuitButton;
        public float fadeSpeed = 4f;
        [Tooltip("How fast the opening fade-in runs behind the end menu (1 = film speed).")]
        public float rewindSpeed = 1.5f;

        public State CurrentState { get; private set; } = State.Menu;

        double viewportTime;

        void Awake()
        {
            if (director != null)
            {
                director.playOnAwake = false;
                director.extrapolationMode = DirectorWrapMode.Hold;
            }
            if (playButton != null)
            {
                playButton.onClick.AddListener(Play);
            }
            if (replayButton != null)
            {
                replayButton.onClick.AddListener(Play);
            }
            if (quitButton != null)
            {
                quitButton.onClick.AddListener(Quit);
            }
            if (endQuitButton != null)
            {
                endQuitButton.onClick.AddListener(Quit);
            }
        }

        void Start()
        {
            ShowMenu();
        }

        void Update()
        {
            HandleKeyboard();

            if (CurrentState == State.Playing && director != null && director.time >= director.duration - 0.02)
            {
                OnCinematicFinished();
            }
            if (CurrentState == State.Finished)
            {
                ReturnToViewport();
            }

            Fade(startMenu, CurrentState == State.Menu);
            Fade(endMenu, CurrentState == State.Finished);
            Fade(letterbox, CurrentState == State.Playing);
        }

        void HandleKeyboard()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            bool start = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
            if (start && CurrentState != State.Playing)
            {
                Play();
            }
            if (Input.GetKeyDown(KeyCode.R))
            {
                Play();
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Quit();
            }
#endif
        }

#if !ENABLE_LEGACY_INPUT_MANAGER
        // Fallback when the project uses the Input System package only: uGUI buttons need an
        // input module from that package, but IMGUI events are native and always delivered.
        // Keys work as above; a click anywhere starts or replays the film.
        void OnGUI()
        {
            Event current = Event.current;
            if (current == null)
            {
                return;
            }
            if (current.type == EventType.KeyDown)
            {
                bool start = current.keyCode == KeyCode.Space || current.keyCode == KeyCode.Return || current.keyCode == KeyCode.KeypadEnter;
                if (start && CurrentState != State.Playing)
                {
                    Play();
                }
                else if (current.keyCode == KeyCode.R && !RecentlyStarted())
                {
                    Play();
                }
                else if (current.keyCode == KeyCode.Escape)
                {
                    Quit();
                }
            }
            else if (current.type == EventType.MouseDown && CurrentState != State.Playing)
            {
                Play();
            }
        }

        bool RecentlyStarted()
        {
            return CurrentState == State.Playing && director != null && director.time < 0.3;
        }
#endif

        /// <summary>Shows the start menu over a paused frame of the cinematic.</summary>
        public void ShowMenu()
        {
            CurrentState = State.Menu;
            Cursor.visible = true;
            if (director != null)
            {
                director.Stop();
                director.time = menuPreviewTime;
                director.Evaluate();
            }
            SetInteractable(startMenu, true);
            SetInteractable(endMenu, false);
        }

        /// <summary>Plays the cinematic from the very beginning.</summary>
        public void Play()
        {
            if (director == null)
            {
                return;
            }
            CurrentState = State.Playing;
            Cursor.visible = false;
            SetInteractable(startMenu, false);
            SetInteractable(endMenu, false);
            director.Stop();
            director.time = 0.0;
            director.Evaluate();
            director.Play();
        }

        /// <summary>Called by the "CinematicFinished" signal or when the Timeline reaches its end.</summary>
        public void OnCinematicFinished()
        {
            if (CurrentState != State.Playing)
            {
                return;
            }
            CurrentState = State.Finished;
            viewportTime = -1.0;
            Cursor.visible = true;
            SetInteractable(endMenu, true);
        }

        // Runs in Update, not in the signal callback: the Timeline graph must not be stopped while it is evaluating.
        void ReturnToViewport()
        {
            if (director == null || viewportTime >= menuPreviewTime)
            {
                return;
            }
            if (viewportTime < 0.0)
            {
                director.Stop();
                viewportTime = 0.0;
            }
            else
            {
                viewportTime = System.Math.Min(viewportTime + Time.unscaledDeltaTime * rewindSpeed, menuPreviewTime);
            }
            director.time = viewportTime;
            director.Evaluate();
        }

        public void Quit()
        {
#if UNITY_EDITOR
            EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Fade(CanvasGroup group, bool visible)
        {
            if (group == null)
            {
                return;
            }
            float target = visible ? 1f : 0f;
            group.alpha = Mathf.MoveTowards(group.alpha, target, fadeSpeed * Time.unscaledDeltaTime);
        }

        static void SetInteractable(CanvasGroup group, bool value)
        {
            if (group == null)
            {
                return;
            }
            group.interactable = value;
            group.blocksRaycasts = value;
        }
    }
}
