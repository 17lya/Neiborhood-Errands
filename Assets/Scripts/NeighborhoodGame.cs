using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeighborhoodErrands
{
    public sealed class NeighborhoodGame : MonoBehaviour
    {
        private sealed class Interaction
        {
            public Vector3 Position;
            public string Label;
            public Action Act;
            public int Crate = -1;
            public GameObject Visual;
        }

        private const float Reach = 1.75f;
        private static readonly Vector3 Planter = new Vector3(5, 0, 1);
        private readonly List<Interaction> interactions = new List<Interaction>();
        private ErrandState state = new ErrandState();
        private SaveSlot save;
        private Transform player;
        private CharacterController controller;
        private Camera view;
        private Interaction nearby;
        private GameObject flowers;
        private bool bagOpen;
        private string message = "Find two tangerines. Mei can trade them for seeds.";
        private GUIStyle title;
        private GUIStyle body;
        private GUIStyle tag;
        private Texture2D panel;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartNeighborhood()
        {
            new GameObject("Neighborhood Errands").AddComponent<NeighborhoodGame>();
        }

        private void Awake()
        {
            save = new SaveSlot(Application.persistentDataPath);
            BuildNeighborhood();
            SyncWorld();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Tab) || (bagOpen && Input.GetKeyDown(KeyCode.Escape)))
                bagOpen = !bagOpen;

            if (Input.GetKeyDown(KeyCode.F5))
                Save();
            if (Input.GetKeyDown(KeyCode.F9))
                Load();

            if (!bagOpen)
            {
                float horizontal = Axis(KeyCode.D, KeyCode.RightArrow, KeyCode.A, KeyCode.LeftArrow);
                float vertical = Axis(KeyCode.W, KeyCode.UpArrow, KeyCode.S, KeyCode.DownArrow);
                var motion = Vector3.ClampMagnitude(new Vector3(horizontal, 0, vertical), 1);
                if (motion.sqrMagnitude > 0)
                {
                    Vector3 next = player.position + motion * (4.2f * Time.deltaTime);
                    next.x = Mathf.Clamp(next.x, -11, 11);
                    next.z = Mathf.Clamp(next.z, -8, 8);
                    controller.Move(next - player.position);
                    player.rotation = Quaternion.LookRotation(-motion);
                }

                nearby = FindNearby();
                if (nearby != null && Input.GetKeyDown(KeyCode.E))
                {
                    nearby.Act();
                    SyncWorld();
                    nearby = FindNearby();
                }
            }
        }

        private static float Axis(KeyCode positive, KeyCode alternatePositive,
            KeyCode negative, KeyCode alternateNegative)
        {
            return (Input.GetKey(positive) || Input.GetKey(alternatePositive) ? 1 : 0)
                - (Input.GetKey(negative) || Input.GetKey(alternateNegative) ? 1 : 0);
        }

        private Interaction FindNearby()
        {
            Interaction best = null;
            float distance = Reach * Reach;
            foreach (Interaction target in interactions)
            {
                if (target.Crate >= 0 && state.WasPicked(target.Crate))
                    continue;
                float candidate = (target.Position - player.position).sqrMagnitude;
                if (candidate < distance)
                {
                    best = target;
                    distance = candidate;
                }
            }
            return best;
        }

        private void Save()
        {
            state.x = player.position.x;
            state.z = player.position.z;
            message = save.Write(state);
        }

        private void Load()
        {
            ErrandState loaded = save.Read(out message);
            if (loaded == null)
                return;

            state = loaded;
            controller.enabled = false;
            player.position = new Vector3(state.x, 0, state.z);
            controller.enabled = true;
            bagOpen = false;
            SyncWorld();
            nearby = FindNearby();
        }

        private void SyncWorld()
        {
            foreach (Interaction target in interactions)
                if (target.Crate >= 0)
                    target.Visual.SetActive(!state.WasPicked(target.Crate));
            flowers.SetActive(state.planted);
        }

        private void Pick(int crate)
        {
            message = state.TryPick(crate) ? "Picked up a tangerine." : "Your bag is full.";
        }

        private void TalkToMei()
        {
            if (state.planted)
                message = "Mei: The new flowers look lovely. Thanks for helping!";
            else if (state.seeds == 1)
                message = "Mei: Take the seeds to the garden planter and use them from your bag.";
            else if (state.TryTrade())
                message = "Mei: Here are your seeds! The garden is east of the square.";
            else
                message = "Mei: Bring me two tangerines and I'll give you a packet of seeds.";
        }

        private void Use(ItemKind item)
        {
            if (!state.TryUse(item, (Planter - player.position).sqrMagnitude < Reach * Reach))
            {
                message = item == ItemKind.Tangerine
                    ? "Save the last two tangerines for Mei."
                    : "Stand beside the garden planter to use the seed packet.";
                return;
            }
            message = item == ItemKind.Tangerine
                ? "You ate a tangerine."
                : "The community garden is in bloom. Errand complete!";
            SyncWorld();
        }

        private void BuildNeighborhood()
        {
            Color cream = ColorOf(0xF5DFB6);
            Color rose = ColorOf(0xBA644C);
            Color teal = ColorOf(0x346B65);
            Color mint = ColorOf(0x91AC79);
            Color wood = ColorOf(0x9B684E);
            Color soil = ColorOf(0x68483E);
            Color yellow = ColorOf(0xF6A442);
            Color pavement = ColorOf(0xCBC1AF);

            var cameraObject = new GameObject("Overview Camera");
            view = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
            view.transform.position = new Vector3(0, 21, -19);
            view.transform.LookAt(new Vector3(0, 0, 1));
            view.orthographic = true;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = ColorOf(0xD7E4D7);
            var sun = new GameObject("Afternoon Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(51, -36, 0);
            sun.color = ColorOf(0xFFF0DC);
            sun.intensity = 1.15f;
            sun.shadows = LightShadows.Soft;
            RenderSettings.ambientLight = ColorOf(0xAAA9A0);

            Box("Grass", new Vector3(0, -.25f, 0), new Vector3(25, .45f, 19), mint);
            Box("Crosswalk path", new Vector3(0, -.05f, -1), new Vector3(24, .10f, 3.4f), pavement);
            Box("Central path", new Vector3(0, -.04f, 0), new Vector3(3.7f, .11f, 18), pavement);

            for (int i = 0; i < 5; i++)
            {
                float x = -10 + 5 * i;
                Box("Row house", new Vector3(x, 2, 8.7f), new Vector3(4.3f, 4, 2.7f),
                    i % 2 == 0 ? cream : ColorOf(0xD6AB86), solid: true);
                Box("Parapet", new Vector3(x, 4.03f, 8.7f), new Vector3(4.5f, .32f, 2.9f), rose);
                Box("Door", new Vector3(x, .8f, 7.32f), new Vector3(.75f, 1.6f, .08f), teal);
                for (int side = -1; side <= 1; side += 2)
                    Box("Window", new Vector3(x + side * 1.14f, 2.6f, 7.31f),
                        new Vector3(.75f, .78f, .08f), teal);
            }

            Box("Market counter", new Vector3(-5, .56f, 2.7f), new Vector3(3.8f, 1.12f, 1.15f), wood, solid: true);
            for (int i = 0; i < 6; i++)
                Box("Awning stripe", new Vector3(-6.65f + i * .66f, 2.8f, 2.74f),
                    new Vector3(.66f, .13f, 1.8f), i % 2 == 0 ? rose : cream);
            Box("Awning post", new Vector3(-6.8f, 1.45f, 3.42f), new Vector3(.12f, 2.9f, .12f), wood);
            Box("Awning post", new Vector3(-3.2f, 1.45f, 3.42f), new Vector3(.12f, 2.9f, .12f), wood);

            var mei = new Vector3(-5, 0, 1.25f);
            Person("Mei", mei, rose);
            interactions.Add(new Interaction { Position = mei, Label = "Talk to Mei", Act = TalkToMei });

            Vector3[] crates = { new Vector3(-8, 0, -.2f), new Vector3(-6, 0, -2.4f),
                new Vector3(-3.6f, 0, -.8f), new Vector3(-8, 0, -3.6f), new Vector3(-4, 0, -4) };
            for (int i = 0; i < crates.Length; i++)
            {
                int index = i;
                var crate = new GameObject("Tangerine crate " + (i + 1)).transform;
                crate.position = crates[i];
                Box("Crate", new Vector3(0, .18f, 0), new Vector3(.78f, .36f, .62f), wood, crate);
                Ball("Tangerine", new Vector3(0, .43f, 0), .28f, yellow, crate);
                interactions.Add(new Interaction { Position = crates[i], Label = "Pick a tangerine",
                    Crate = i, Visual = crate.gameObject, Act = () => Pick(index) });
            }

            Box("Community garden", Planter + new Vector3(0, .23f, 0), new Vector3(2.35f, .46f, 1.35f), wood, solid: true);
            Box("Soil", Planter + new Vector3(0, .48f, 0), new Vector3(2.12f, .07f, 1.12f), soil);
            flowers = new GameObject("Garden flowers");
            flowers.transform.position = Planter;
            for (int i = 0; i < 7; i++)
            {
                var stem = new Vector3(-.87f + .29f * i, .67f, i % 2 == 0 ? .20f : -.20f);
                Box("Stem", stem, new Vector3(.07f, .34f, .07f), teal, flowers.transform);
                Ball("Flower", stem + Vector3.up * .24f, .23f,
                    i % 2 == 0 ? yellow : rose, flowers.transform);
            }
            interactions.Add(new Interaction { Position = Planter, Label = "Inspect planter",
                Act = () => message = state.planted ? "The flowers are growing." : "Open your bag here to plant seeds." });

            for (int i = 0; i < 6; i++)
            {
                var tree = new Vector3(i < 3 ? -10 : 10, 0, -6 + i % 3 * 5);
                Box("Trunk", tree + Vector3.up, new Vector3(.32f, 2, .32f), wood, solid: true);
                Ball("Tree canopy", tree + Vector3.up * 2.45f, 2.1f, teal);
            }

            player = Person("Player", Vector3.zero, teal);
            controller = player.gameObject.AddComponent<CharacterController>();
            controller.radius = .33f;
            controller.height = 1.62f;
            controller.center = Vector3.up * .81f;
            player.position = new Vector3(state.x, 0, state.z);
        }

        private Transform Person(string name, Vector3 position, Color shirt)
        {
            var person = new GameObject(name).transform;
            person.position = position;
            Box("Trousers", new Vector3(0, .28f, 0), new Vector3(.4f, .56f, .3f), ColorOf(0x343D42), person);
            Box("Shirt", new Vector3(0, .86f, 0), new Vector3(.6f, .64f, .36f), shirt, person);
            Ball("Head", new Vector3(0, 1.39f, 0), .45f, ColorOf(0xEDB998), person);
            Box("Cap", new Vector3(0, 1.59f, -.05f), new Vector3(.49f, .13f, .53f), ColorOf(0xF5DFB6), person);
            return person;
        }

        private void Box(string label, Vector3 position, Vector3 size, Color color,
            Transform parent = null, bool solid = false)
        {
            Primitive(PrimitiveType.Cube, label, position, size, color, parent, solid);
        }

        private void Ball(string label, Vector3 position, float diameter, Color color, Transform parent = null)
        {
            Primitive(PrimitiveType.Sphere, label, position, Vector3.one * diameter, color, parent, false);
        }

        private void Primitive(PrimitiveType shape, string label, Vector3 position, Vector3 size,
            Color color, Transform parent, bool solid)
        {
            GameObject piece = GameObject.CreatePrimitive(shape);
            piece.name = label;
            piece.transform.SetParent(parent != null ? parent : transform, false);
            piece.transform.localPosition = position;
            piece.transform.localScale = size;
            piece.GetComponent<Renderer>().material.color = color;
            piece.GetComponent<Collider>().enabled = solid;
        }

        private static Color ColorOf(int rgb)
        {
            return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        }

        private void LateUpdate()
        {
            view.orthographicSize = Mathf.Max(10.4f, 13.2f / view.aspect);
        }

        private void OnGUI()
        {
            if (title == null)
                CreateStyles();
            float scale = Mathf.Min(Screen.width / 960f, Screen.height / 600f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float width = Screen.width / scale;
            float height = Screen.height / scale;

            if (!bagOpen)
            {
                WorldLabel("MEI'S MARKET", new Vector3(-5, 3.28f, 2.5f), scale);
                WorldLabel("COMMUNITY GARDEN", Planter + Vector3.up * 1.6f, scale);
            }
            DrawPanel(new Rect(22, 22, 366, 114));
            GUI.Label(new Rect(38, 34, 330, 33), "Neighborhood errands", title);
            GUI.Label(new Rect(38, 75, 330, 42), Objective(), body);

            var footer = new Rect(22, height - 112, width - 44, 90);
            DrawPanel(footer);
            GUI.Label(new Rect(38, footer.y + 10, footer.width - 32, 29), message, body);
            string action = nearby != null && !bagOpen ? "E  " + nearby.Label : "WASD / arrows  Move";
            GUI.Label(new Rect(38, footer.y + 49, 360, 23), action, body);
            if (GUI.Button(new Rect(width - 318, footer.y + 45, 100, 29), "Bag  [Tab]"))
                bagOpen = !bagOpen;
            if (GUI.Button(new Rect(width - 208, footer.y + 45, 83, 29), "Save [F5]"))
                Save();
            if (GUI.Button(new Rect(width - 115, footer.y + 45, 77, 29), "Load [F9]"))
                Load();

            if (bagOpen)
                DrawBag(new Rect((width - 390) / 2, (height - 204) / 2, 390, 204));
        }

        private string Objective()
        {
            if (state.planted)
                return "Errand complete. The community garden is in bloom.";
            if (state.seeds == 1)
                return "Go to the garden and use the seeds from your bag.";
            return "Bring Mei two tangerines.  (" +
                Mathf.Min(state.tangerines, ErrandState.TradePrice) + "/" + ErrandState.TradePrice + ")";
        }

        private void DrawBag(Rect frame)
        {
            DrawPanel(frame);
            GUI.Label(new Rect(frame.x + 16, frame.y + 11, 240, 35), "Bag", title);
            GUI.Label(new Rect(frame.x + 272, frame.y + 18, 99, 23),
                state.Total + " / " + ErrandState.Capacity + " slots", body);
            DrawItem(frame, 61, ItemKind.Tangerine, "Tangerine", "Eat");
            DrawItem(frame, 103, ItemKind.SeedPacket, "Seed packet", "Plant");
            if (GUI.Button(new Rect(frame.x + 16, frame.y + 151, 91, 30), "Close"))
                bagOpen = false;
        }

        private void DrawItem(Rect frame, float row, ItemKind item, string label, string action)
        {
            int count = state.Count(item);
            GUI.Label(new Rect(frame.x + 16, frame.y + row, 242, 28), label + "  × " + count, body);
            GUI.enabled = count > 0;
            if (GUI.Button(new Rect(frame.x + 278, frame.y + row, 94, 28), action))
                Use(item);
            GUI.enabled = true;
        }

        private void WorldLabel(string label, Vector3 position, float scale)
        {
            Vector3 point = view.WorldToScreenPoint(position);
            var frame = new Rect(point.x / scale - 92, (Screen.height - point.y) / scale - 13, 184, 26);
            DrawPanel(frame);
            GUI.Label(frame, label, tag);
        }

        private void DrawPanel(Rect frame) => GUI.DrawTexture(frame, panel);

        private void CreateStyles()
        {
            panel = new Texture2D(1, 1);
            panel.SetPixel(0, 0, new Color(.08f, .16f, .15f, .94f));
            panel.Apply();
            title = new GUIStyle(GUI.skin.label) { fontSize = 25, fontStyle = FontStyle.Bold };
            body = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true };
            tag = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter };
            title.normal.textColor = ColorOf(0xFFF2D6);
            body.normal.textColor = ColorOf(0xFFF2D6);
            tag.normal.textColor = ColorOf(0xFFF2D6);
        }

        private void OnDestroy()
        {
            if (panel != null)
                Destroy(panel);
        }
    }
}
