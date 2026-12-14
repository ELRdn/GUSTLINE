using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using static UnityEngine.Mathf;

namespace Gust
{
    public sealed partial class Arena
    {
        enum Page { Home, Help, Ready, Fight, Pause, Results }
        Page screen, fromHelp, paused;
        Match match = new Match();
        Score score;
        int row, human, countdown, hover = -1, helpRow;
        float elapsed;
        bool duo, muted, snapView = true;
        Vector2 pointer;
        readonly Controls[] held = new Controls[2], queued = new Controls[2];
        static readonly string[] Names = { "KITE", "MICA" };

        void Awake()
        {
            QualitySettings.vSyncCount = 1;
            Application.targetFrameRate = 120;
            score = gameObject.AddComponent<Score>();
            muted = PlayerPrefs.GetInt("silent",0) != 0;
            score.Mute(muted);
            World();
            Interface();
        }

        static bool Press(ButtonControl b) => b != null && b.wasPressedThisFrame;
        static bool Hold(ButtonControl b) => b != null && (b.isPressed || b.wasPressedThisFrame);

        Controls Read(int player)
        {
            var k = Keyboard.current;
            var pads = Gamepad.all;
            int device = !duo ? 0 : pads.Count == 1 ? 1-player : player;
            var pad = device < pads.Count ? pads[device] : null;
            bool first = player == 0 || !duo;
            bool left = Hold(first ? k?.aKey : k?.leftArrowKey) || Hold(pad?.dpad.left) || pad?.leftStick.x.ReadValue() < -.38f;
            bool right = Hold(first ? k?.dKey : k?.rightArrowKey) || Hold(pad?.dpad.right) || pad?.leftStick.x.ReadValue() > .38f;
            return new Controls {
                Move = (right ? 1 : 0) - (left ? 1 : 0),
                Jump = Hold(first ? k?.wKey : k?.upArrowKey) || (first && Hold(k?.spaceKey)) || Hold(pad?.buttonSouth),
                Drop = Hold(first ? k?.sKey : k?.downArrowKey) || Hold(pad?.dpad.down) || pad?.leftStick.y.ReadValue() < -.52f,
                Light = Hold(first ? k?.fKey : k?.jKey) || Hold(pad?.buttonWest),
                Heavy = Hold(first ? k?.gKey : k?.kKey) || Hold(pad?.buttonNorth),
                Guard = Hold(first ? k?.hKey : k?.lKey) || Hold(pad?.rightShoulder) || Hold(pad?.leftShoulder)
            };
        }

        void Begin()
        {
            match = new Match();
            screen = Page.Ready;
            countdown = 144;
            elapsed = shake = 0;
            for (int i=0;i<2;i++) { queued[i]=default; impact[i]=land[i]=0; }
            ResetEffects();
            score.Music(true);
            score.Play(Cue.Count);
        }

        void Home()
        {
            screen = Page.Home;
            row = duo ? 1 : 0;
            match = new Match();
            score.Music(false);
            shake = 0;
            ResetEffects();
        }

        void Pause()
        {
            paused = screen;
            screen = Page.Pause;
            row = 0;
            score.Play(Cue.Pause);
            score.Music(false);
        }

        void Resume()
        {
            screen = paused;
            score.Music(true);
            score.Play(Cue.Confirm);
        }

        void OnApplicationFocus(bool focus)
        {
#if !GUST_QA
            if (!focus && (screen == Page.Fight || screen == Page.Ready)) Pause();
#endif
        }

        void Menu(bool accept, bool back, int nav, bool change)
        {
            var mouse = Mouse.current;
            Vector2 pos = mouse == null ? pointer : mouse.position.ReadValue();
            bool click = Press(mouse?.leftButton);
            if ((pos != pointer || click) && hover >= 0) row = hover;
            pointer = pos;
            if (screen==Page.Home && click && hover==0 && mousePos.x>=385)
                change=true;
            else accept |= click && hover >= 0;
            if (screen == Page.Help)
            {
                if (accept || back) { screen = fromHelp; row = helpRow; score.Play(Cue.Select); }
                return;
            }
            if (back)
            {
                if (screen == Page.Pause) Resume();
                else if (screen == Page.Results) Home();
                else row = 3;
                return;
            }
            int count = screen == Page.Results ? 2 : 4;
            if (nav != 0)
            {
                row = (row + nav + count) % count;
                score.Play(Cue.Select);
            }
            if (screen == Page.Home && change)
            {
                row = 0;
                human = 1-human;
                score.Play(Cue.Select);
            }
            if (!accept) return;
            score.Play(Cue.Confirm);
            if (screen == Page.Home && row == 2 || screen == Page.Pause && row == 2)
            {
                fromHelp = screen;
                helpRow = row;
                screen = Page.Help;
            }
            else if (screen == Page.Home)
            {
                if (row == 3) { Application.Quit(); return; }
                duo = row == 1;
                Begin();
            }
            else if (screen == Page.Pause)
            {
                if (row == 0) Resume();
                else if (row == 1) Begin();
                else Home();
            }
            else if (row == 0) Begin();
            else Home();
        }

        void Update()
        {
            var k = Keyboard.current;
            var pad = Gamepad.current;
            float dt = Min(.1f, Time.unscaledDeltaTime);
            float ratio = Screen.width/(float)Max(1,Screen.height);
            const float target = 16f/9;
            lens.rect = ratio > target ? new Rect((1-target/ratio)*.5f,0,target/ratio,1)
                : new Rect(0,(1-ratio/target)*.5f,1,ratio/target);
            lens.aspect = target;
            if (Press(k?.mKey) || Press(pad?.selectButton))
            {
                muted = !muted;
                score.Mute(muted);
                PlayerPrefs.SetInt("silent",muted ? 1 : 0);
                score.Play(Cue.Select);
            }
            bool start = Press(pad?.startButton);
            bool back = Press(k?.escapeKey) || (start && screen!=Page.Home && screen!=Page.Results);
            if (screen == Page.Fight || screen == Page.Ready)
            {
                if (back) Pause();
                else Run(dt);
            }
            else
            {
                bool down = Press(k?.downArrowKey) || Press(k?.sKey) || Press(pad?.dpad.down) || Press(pad?.leftStick.down);
                bool up = Press(k?.upArrowKey) || Press(k?.wKey) || Press(pad?.dpad.up) || Press(pad?.leftStick.up);
                bool change = Press(k?.aKey) || Press(k?.dKey) || Press(k?.leftArrowKey) || Press(k?.rightArrowKey)
                    || Press(pad?.dpad.left) || Press(pad?.dpad.right) || Press(pad?.leftStick.right) || Press(pad?.leftStick.left);
                Menu(Press(k?.enterKey) || Press(k?.spaceKey) || Press(pad?.buttonSouth) || (start && !back), back || Press(pad?.buttonEast),
                    down ? 1 : up ? -1 : 0, change);
            }
            FrameWorld(dt, snapView);
            snapView = false;
            Draw();
        }

        // Latch short presses between 60 Hz ticks, even when rendering at 144 Hz.
        void Run(float dt)
        {
            for (int i=0;i<2;i++)
            {
                held[i] = Read(i);
                queued[i].Move = held[i].Move;
                queued[i].Light |= held[i].Light;
                queued[i].Heavy |= held[i].Heavy;
                queued[i].Guard |= held[i].Guard;
                queued[i].Jump |= held[i].Jump;
                queued[i].Drop |= held[i].Drop;
            }
            elapsed += dt;
            while (elapsed >= 1f/60)
            {
                elapsed -= 1f/60;
                if (screen == Page.Ready)
                {
                    countdown--;
                    if (countdown == 0) { screen=Page.Fight; score.Play(Cue.Go); }
                    else if (countdown%48 == 0) score.Play(Cue.Count);
                }
                else
                {
                    match.Step(duo || human==0 ? queued[0] : match.Cpu(0), duo || human==1 ? queued[1] : match.Cpu(1));
                    for (int i=0;i<2;i++) Feedback(i);
                    if (match.Winner != -1)
                    {
                        screen=Page.Results;
                        row=0;
                        score.Music(false);
                        score.Play(Cue.Win);
                        break;
                    }
                }
                for (int i=0;i<2;i++) queued[i] = held[i];
            }
        }
    }
}
