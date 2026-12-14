#if GUST_QA
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Gust
{
    public sealed partial class Arena
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void ValidateBuild()
        {
            var game=FindAnyObjectByType<Arena>();
            Application.runInBackground=true;
            game.StartCoroutine(game.Check());
        }

        IEnumerator Check()
        {
            string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../Logs"));
            var target = new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);
            lens.targetTexture=target;
            var overlay=sheet.GetComponentInParent<Canvas>();
            overlay.renderMode=RenderMode.ScreenSpaceCamera;
            overlay.worldCamera=lens;
            overlay.planeDistance=2;
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=60;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard=InputSystem.AddDevice<Keyboard>();
            void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
            IEnumerator Tap(Key key)
            {
                Keys(key);
                yield return null;
                Keys();
                yield return null;
            }
            void Require(bool ok,string condition)
            {
                if (!ok) { Debug.LogError("QA failed: "+condition); Application.Quit(2); throw new Exception(condition); }
            }
            IEnumerator Photo(string name)
            {
                yield return null;
                Canvas.ForceUpdateCanvases();
                lens.Render();
                var previous = RenderTexture.active;
                RenderTexture.active=target;
                var tex=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                tex.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);
                tex.Apply();
                RenderTexture.active=previous;
                using (var file = File.Create(Path.Combine(folder,name+".ppm")))
                {
                    byte[] header = System.Text.Encoding.ASCII.GetBytes($"P6\n{tex.width} {tex.height}\n255\n");
                    file.Write(header,0,header.Length);
                    byte[] rgb = tex.GetRawTextureData();
                    Require(tex.GetPixel(tex.width/2,tex.height/2).maxColorComponent>.05f, "blank capture: "+name);
                    int stride = tex.width*3;
                    for (int y=tex.height-1;y>=0;y--) file.Write(rgb,y*stride,stride);
                }
                Destroy(tex);
            }
            yield return new WaitForSeconds(.7f);
            yield return Photo("home");
            yield return Tap(Key.DownArrow);
            yield return Tap(Key.DownArrow);
            yield return Tap(Key.Enter);
            Require(screen==Page.Help,"help screen");
            yield return Photo("help");
            yield return Tap(Key.Escape);
            yield return Tap(Key.UpArrow);
            yield return Tap(Key.Enter);
            Require(duo && screen==Page.Ready,"local match");
            while(screen==Page.Ready || match.Tick<39) yield return null;
            Require(FindAnyObjectByType<AudioListener>()!=null && score.GetComponents<AudioSource>().Length>=2,
                "sound sources");
            yield return Photo("match");
            sheet.gameObject.SetActive(false);
            foreach (var item in pilot) foreach (var renderer in item.GetComponentsInChildren<MeshRenderer>())
                renderer.enabled=false;
            foreach (var item in shadow) item.GetComponent<Renderer>().enabled=false;
            yield return Photo("stage");
            foreach (var item in shadow) item.GetComponent<Renderer>().enabled=true;
            foreach (var item in pilot) foreach (var renderer in item.GetComponentsInChildren<MeshRenderer>())
                renderer.enabled=true;
            sheet.gameObject.SetActive(true);
            yield return Tap(Key.Escape);
            int t=match.Tick;
            yield return new WaitForSeconds(.12f);
            Require(screen==Page.Pause && t==match.Tick,"pause");
            yield return Photo("pause");
            yield return Tap(Key.Escape);
            Keys(Key.D,Key.LeftArrow);
            while (match.Players[1].X-match.Players[0].X>1.5f && match.Tick<t+80) yield return null;
            Keys();
            yield return null;
            Debug.Log($"QA approach t={match.Tick} x={match.Players[0].X} vs {match.Players[1].X}");
            yield return Tap(Key.F);
            int attackTick=match.Tick;
            while (match.Tick<attackTick+30 && match.Players[1].Damage==0) yield return null;
            Debug.Log($"QA attack t={match.Tick} p1={match.Players[0].State} x={match.Players[0].X} vs {match.Players[1].X}");
            Require(match.Players[1].Damage>0,"keyboard movement and hit");
            yield return Photo("hit");
            yield return Tap(Key.UpArrow);
            // Finish using the actual physics and stage bounds, skipping presentation in between.
            for (int j=0;j<4000 && match.Winner<0;j++)
                match.Step(default,new Controls{Move=1});
            yield return new WaitForSeconds(.12f);
            Require(match.Winner==0 && screen==Page.Results,"ring outs and winner");
            yield return Photo("win");
            yield return Tap(Key.Enter);
            Require(screen==Page.Ready && match.Players[1].Stocks==3 && match.Tick==0,"rematch");
            while (screen==Page.Ready) yield return null;
            if (Gamepad.all.Count==0)
            {
                var pad=InputSystem.AddDevice<Gamepad>();
                InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.South));
                yield return null;
                InputSystem.QueueStateEvent(pad,new GamepadState());
                for(int j=0;j<7;j++) yield return null;
                Require(match.Players[1].Y>0 && match.Players[0].Grounded,"one gamepad drives 2P");
                Debug.Log("QA gamepad jump: 2P");
                InputSystem.RemoveDevice(pad);
            }
            yield return Tap(Key.Escape);
            yield return Tap(Key.UpArrow);
            yield return Tap(Key.Enter);
            Require(screen==Page.Home,"return home");
            yield return Tap(Key.LeftArrow);
            yield return Tap(Key.Enter);
            Require(screen==Page.Ready && !duo && human==1,"CPU side switch");
            while(screen==Page.Ready || match.Tick<67) yield return null;
            Require(match.Tick>0 && match.Players[0].X!=-3.2f,"CPU active");
            yield return Photo("cpu");
            Debug.Log("GUST_QA PASS");
            Application.Quit(0);
        }
    }
}
#endif
