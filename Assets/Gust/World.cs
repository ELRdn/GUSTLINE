using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;

namespace Gust
{
    public sealed partial class Arena
    {
        static readonly Color Ink = RGB(0x112740), Cream = RGB(0xFFFAE7), Gold = RGB(0xFFD349);
        static readonly Color[] Team = { RGB(0xFF5837), RGB(0x04C9B3) };
        static Color RGB(int h) => new Color32((byte)(h >> 16), (byte)(h >> 8), (byte)h, 255);
        readonly Dictionary<string, Material> colors = new();
        readonly Transform[] pilot = new Transform[2], shadow = new Transform[2];
        readonly Dictionary<string, Transform>[] joints = { new(), new() };
        readonly Dictionary<string, Quaternion>[] rest = { new(), new() };
        readonly List<Transform> shelves = new();
        readonly float[] land = new float[2], turn = { -45, 45 }, impact = new float[2];
        Camera lens;
        Transform sky;
        Vector3 center;
        float zoom, shake, clock;

        Transform Model(string id)
        {
            var model = Instantiate(Resources.Load<GameObject>("Models/" + id));
            model.name = id;
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>())
            {
                var slots = r.sharedMaterials;
                for (int j = 0; j < slots.Length; j++)
                {
                    string name = slots[j].name;
                    if (!colors.TryGetValue(name, out var mat))
                    {
                        string hex = name.Substring(name.LastIndexOf('_') + 1, 6);
                        Color tint = RGB(Convert.ToInt32(hex, 16));
                        bool stage = id=="Port" || id=="Horizon";
                        mat = new Material(stage ? caldera : paint) { color = tint, name = name };
                        if (stage)
                        {
                            string family=name.Split('_')[0];
                            int kind=family switch
                            {
                                "Metal" or "Enamel" => 1, "Glass" => 2, "Leaf" => 3,
                                "Fire" or "Flux" => 4, "Silk" => 5, _ => 0
                            };
                            mat.SetFloat("_SurfaceID",kind);
                            mat.SetFloat("_Radiance",family=="Fire" ? 2.8f : family=="Flux" ? 3.5f : 0);
                        }
                        else mat.SetFloat("_Smoothness", .27f);
                        colors[name] = mat;
                    }
                    slots[j] = mat;
                }
                r.sharedMaterials = slots;
                if (id == "Port" && r.name.StartsWith("Balcony_",StringComparison.Ordinal))
                    shelves.Add(r.transform);
            }
            return model.transform;
        }

        void World()
        {
            var go = new GameObject("Race camera", typeof(Camera), typeof(AudioListener));
            go.tag = "MainCamera";
            lens = go.GetComponent<Camera>();
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = Ink;
            lens.orthographic = true;
            lens.nearClipPlane = .1f;
            lens.farClipPlane = 110;
            lens.transform.rotation = Quaternion.Euler(10, 0, 0);
            var data = lens.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            var volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            var glow = volume.profile.Add<Bloom>();
            glow.intensity.Override(.33f);
            glow.threshold.Override(1.18f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = RGB(0xE9F5FF);
            RenderSettings.ambientEquatorColor = RGB(0xC6DAFF);
            RenderSettings.ambientGroundColor = RGB(0xB0ACC4);
            var key = new GameObject("Morning").AddComponent<Light>();
            key.type = LightType.Directional;
            key.transform.rotation = Quaternion.Euler(46, 32, 0);
            key.color = RGB(0xFFF1DC);
            key.intensity = 1.24f;
            key.shadows = LightShadows.Soft;
            key.shadowStrength = .55f;
            RenderSettings.sun = key;
            var tex = Resources.Load<Texture2D>("Caldera/Cataracts");
            tex.wrapMode = TextureWrapMode.Clamp;
            sky = GameObject.CreatePrimitive(PrimitiveType.Quad).transform;
            sky.name = "Sky";
            Destroy(sky.GetComponent<Collider>());
            sky.GetComponent<Renderer>().sharedMaterial = new Material(flat) { mainTexture = tex };
            Model("Port").rotation = Quaternion.Euler(0,180,0);
            Model("Horizon").rotation = Quaternion.Euler(0,180,0);
            for (int i = 0; i < 2; i++)
            {
                pilot[i] = new GameObject(i == 0 ? "KITE" : "MICA").transform;
                var figure = Model(i == 0 ? "Kite" : "Mica");
                figure.SetParent(pilot[i], false);
                foreach (var node in figure.GetComponentsInChildren<Transform>())
                    if (node.name.StartsWith("Pivot", StringComparison.Ordinal))
                    {
                        joints[i].Add(node.name, node);
                        rest[i].Add(node.name, node.localRotation);
                    }
                shadow[i] = GameObject.CreatePrimitive(PrimitiveType.Quad).transform;
                shadow[i].rotation = Quaternion.Euler(90,0,0);
                Destroy(shadow[i].GetComponent<Collider>());
                shadow[i].GetComponent<Renderer>().sharedMaterial = new Material(contact);
            }
        }

        void Joint(int i, string name, float bend, float yaw = 0, float roll = 0)
        {
            Transform part = joints[i][name];
            part.localRotation = rest[i][name];
            var space = pilot[i].rotation;
            part.rotation = space * Quaternion.Euler(bend, yaw, roll) * Quaternion.Inverse(space) * part.rotation;
        }

        void Pose(int i, Fighter f, bool title)
        {
            var root = pilot[i];
            bool active = f.State != ActionState.Out || title;
            root.gameObject.SetActive(active);
            float x = title ? (i == 0 ? 1.25f : 4.96f) : f.X;
            float y = title ? 0 : f.Y;
            float size = title ? 1.72f : 1;
            float surface = !title && Match.OnShelf(x) && y >= Match.Shelf ? Match.Shelf : 0;
            shadow[i].gameObject.SetActive(active && Abs(x) <= Match.Edge && y >= 0);
            float z = surface > 0 ? 1.39f : 0;
            shadow[i].position = new Vector3(x, surface+.058f-z*Tan(10*Deg2Rad), z);
            shadow[i].localScale = new Vector3(1.57f,1.23f,1) * (size / (1 + .28f * (y - surface)));
            if (!active) return;
            float beat = clock * 3.9f + i * 2;
            float pace = f.State == ActionState.Run ? Sin(f.Frame * .5f) : 0;
            bool dodge = f.State == ActionState.Dodge, guard = f.State == ActionState.Guard;
            bool heavy = f.State == ActionState.Heavy;
            float lift = f.Grounded ? 0 : Clamp(f.VY / 19f,-1,1);
            float reach = 0, wind = 0, fall = 0;
            if (heavy || f.State == ActionState.Light)
            {
                int start = heavy ? (i == 0 ? 12 : 15) : i == 0 ? 4 : 5;
                wind = Sin(PI * Clamp01(f.Frame / (float)start));
                reach = Clamp01((f.Frame-start+2)/2f) * (1-SmoothStep(0,1,(f.Frame-start-3)/(heavy ? 13f : 7f)));
            }
            if (f.State == ActionState.Stun) fall = -Clamp(f.VY * 3, -20, 60);
            float lean = fall + 10 * Abs(pace) + (guard ? 21 : 0) + (dodge ? 47 : 0) + reach*23 - wind*19;
            float squash = .018f*Sin(beat) - land[i]*.16f - wind*.09f - (guard ? .14f : 0);
            root.localScale = new Vector3(1-squash*.51f, 1+squash, 1-squash*.51f)*size;
            root.position = new Vector3(x, y + Abs(pace)*.085f, i*.08f);
            float angle = title ? (i == 0 ? -23 : 29) : -f.Face * 58;
            turn[i] = title ? angle : MoveTowardsAngle(turn[i], angle, Time.unscaledDeltaTime*1550);
            root.rotation = Quaternion.Euler(0, 180+turn[i],0);
            Joint(i,"PivotBody",lean,wind*32 - reach*26, Sin(beat)*2);
            Joint(i,"PivotHead",-lean*.56f+Sin(beat)*3, title ? -5 : f.Face*12, title ? (i==0?6:-6) : -pace*6);
            Joint(i,"PivotTail",10*Sin(beat), 13*Cos(beat));
            float run = pace*43;
            float ready = guard ? -82 : -13 + Sin(beat)*5;
            float strike = heavy && i==1 ? 141 : 95;
            Joint(i,"PivotArmL",ready+run+wind*47-reach*strike-lift*32,0, -7-lift*24);
            Joint(i,"PivotArmR",ready-run-(heavy ? reach*strike : -reach*27)+lift*29,0,7+lift*24);
            Joint(i,"PivotLegL",-run-Abs(lift)*44+wind*15);
            Joint(i,"PivotLegR",run+Abs(lift)*32+(dodge ? 60 : 0));
        }

        void FrameWorld(float dt, bool snap)
        {
            bool title = screen == Page.Home || screen == Page.Help;
            if (screen != Page.Pause)
            {
                clock += dt;
                shake = MoveTowards(shake,0,dt*1.8f);
                for (int i=0;i<2;i++)
                {
                    land[i] = MoveTowards(land[i],0,dt*6.8f);
                    impact[i] = MoveTowards(impact[i],0,dt*5);
                    Pose(i,match.Players[i],title);
                }
            }
            var a = match.Players[0]; var b = match.Players[1];
            float x1 = Clamp(a.X,-12,12), x2 = Clamp(b.X,-12,12);
            float y1 = Clamp(a.Y,-6,11), y2 = Clamp(b.Y,-6,11);
            float cx = Clamp((x1+x2)*.35f,-4f,4f);
            float cy = (Max(3,Max(y1,y2)+2.45f) + Min(-1.24f,Min(y1,y2)))*.5f;
            float height = Max(5.93f, (Max(Abs(x1-cx),Abs(x2-cx))+2.45f)/lens.aspect);
            height = Max(height, Max(Abs(Max(y1,y2)+2.45f-cy)+1, Abs(Min(y1,y2)-cy)+1.6f));
            Vector3 to = title ? new Vector3(0,1.86f,0) : new Vector3(cx,cy,0);
            float aim = title ? 4.45f : height;
            float speed = snap ? 1 : 1-Exp(-dt*9);
            zoom = Lerp(zoom,aim,speed);
            center = Vector3.Lerp(center,to,speed);
            var offset = new Vector3(Sin(clock*143), Cos(clock*131),0)*shake;
            lens.orthographicSize = zoom;
            lens.transform.position = center+offset-lens.transform.forward*28;
            sky.position = center + lens.transform.forward*60
                - lens.transform.right * (.09f*center.x) - lens.transform.up * (.074f*center.y);
            sky.rotation = lens.transform.rotation;
            float span = zoom*2.16f + .43f;
            sky.localScale = new Vector3(span*lens.aspect,span,1);
            foreach (var t in shelves) t.gameObject.SetActive(!title);
        }
    }
}
