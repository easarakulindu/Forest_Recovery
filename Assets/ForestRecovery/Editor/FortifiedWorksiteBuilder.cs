using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static ForestRecovery.Editor.ForestPrototypeBuilder;
using static ForestRecovery.Editor.WorksiteMissionBuilder;
using Object = UnityEngine.Object;
using Task = ForestRecovery.WorksiteOperation.Task;
using Action = ForestRecovery.WorksiteOperation.ActionKind;
using Gate = ForestRecovery.WorksiteOperation.Gate;

namespace ForestRecovery.Editor
{
    internal sealed class FortifiedWorksiteBuilder
    {
        internal const string ScenePath = "Assets/ForestRecovery/Scenes/Mission01_FortifiedWorksite.unity";
        private const string NavMeshPath = "Assets/ForestRecovery/Scenes/Mission01_FortifiedWorksiteNavMesh.asset";
        private const string Art = "Assets/ForestRecovery/Art/";
        private readonly List<Gate> gates = new();
        private readonly List<LoggingWorker> personnel = new();
        private readonly List<Transform> rollers = new();
        private Material gravel, soil, iron, canvas, shade, timber, marker, amber, olive, paper, foliage;

        public static void Build()
        {
            if (File.Exists(ScenePath)) throw new IOException("Open the saved Fortified Worksite scene to edit its layout.");
            var scene = EditorSceneManager.OpenScene(WorksitePath);
            var mission = Object.FindAnyObjectByType<WorksiteMission>();
            var layout = GameObject.Find("Worksite greybox").transform;
            new FortifiedWorksiteBuilder().BuildLayout(mission, layout);
            BakeNavigation(layout, NavMeshPath);
            var nav = AssetDatabase.LoadAssetAtPath<UnityEngine.AI.NavMeshData>(NavMeshPath);
            nav.name = Path.GetFileNameWithoutExtension(NavMeshPath);
            EditorUtility.SetDirty(nav);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Could not save the fortified worksite.");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }
                .Concat(EditorBuildSettings.scenes.Where(item => item.path != ScenePath)).ToArray();
            AssetDatabase.SaveAssets();
        }

        private void BuildLayout(WorksiteMission mission, Transform layout)
        {
            gravel = Material("Fortress worn road", new Color(.315f, .276f, .216f));
            soil = Material("Fortress cut timber soil", new Color(.178f, .139f, .108f));
            iron = Material("Fortress dark steel", new Color(.115f, .155f, .175f));
            canvas = Material("Fortress khaki canvas", new Color(.399f, .377f, .227f));
            shade = Material("Fortress dark canvas", new Color(.279f, .271f, .155f));
            timber = Material("Fortress weathered wood", new Color(.294f, .204f, .123f));
            marker = Material("Fortress route teal", new Color(.22f, .70f, .63f));
            amber = Material("Fortress warning amber", new Color(.81f, .483f, .152f));
            olive = Material("Fortress woodland floor", new Color(.138f, .226f, .142f));
            paper = Material("Fortress chart paper", new Color(.81f, .734f, .521f));
            foliage = Material("Rainy bush cover", new Color(.095f, .27f, .17f));

            foreach (string name in new[] { "North ridge", "Vehicle placeholder", "Extraction ring" })
                Object.DestroyImmediate(layout.Find(name).gameObject);
            mission.keyPickup.SetActive(false);
            foreach (var worker in mission.workers)
            {
                if (worker.waypoints.Length > 0) Object.DestroyImmediate(worker.waypoints[0].parent.gameObject);
                Object.DestroyImmediate(worker.gameObject);
            }
            var operation = mission.gameObject.AddComponent<WorksiteOperation>();
            mission.operation = operation;
            operation.mission = mission;
            operation.startConcealed = true;

            var forest = Node("Forest and active cutline", layout, Vector3.zero);
            var yard = Node("Walled transport and storage yard", layout, Vector3.zero);
            var camp = Node("Walled inner camp and four tents", layout, Vector3.zero);
            var escape = Node("Emergency corridor and creek radio", layout, Vector3.zero);

            Box("Woodland ground", forest, P(0,-.42f,30), P(93,.80f,95), olive);
            Box("Yard surface", yard, P(0,-.242f,49), P(55.7f,.45f,51.5f), soil, false);
            Box("Inner camp surface", camp, P(0,-.228f,53), P(27.5f,.43f,24f), gravel, false);
            Box("North woodland bank", forest, P(0,.93f,77.2f), P(93,1.95f,1.3f), timber);
            Box("West woodland bank", forest, P(-46,.93f,30), P(1.3f,1.95f,94), timber);
            Box("East woodland bank", forest, P(46,.93f,30), P(1.3f,1.95f,94), timber);
            Box("South woodland bank", forest, P(0,.93f,-17), P(93,1.95f,1.3f), timber);
            TreeEdges(forest, escape);

            var proof2 = Pin("Protected boundary photo", forest, P(-1.9f,1.25f,13.6f), marker);
            var proof3 = Pin("Tagged timber photo", forest, P(.05f,1.22f,14.7f), amber);
            Sign("PROTECTED FOREST", forest, P(-2.1f,.76f,13.65f), marker, 1.72f);
            CutStumps(forest);
            Road(forest, P(-10,0,17), P(-4,0,22.4f), 2.3f, gravel);
            Road(forest, P(-10,0,17), P(-18,0,22.5f), 1.23f, gravel);

            Task enterYard = Enclosure(yard, "TRANSPORT YARD", 28, 23, 75, -4, -18, 4);
            Task enterCamp = Enclosure(camp, "INNER CAMP", 13.8f, 41, 65, 7, -10, 8);
            Road(yard, P(-4,0,23.3f), P(-1,0,32), 4.5f, gravel);
            Road(yard, P(-1,0,32), P(7,0,40.65f), 4.8f, gravel);
            Road(yard, P(-18,0,23.6f), P(-14,0,31), 1.41f, gravel);
            Road(yard, P(-14,0,31), P(-10,0,40.7f), 1.42f, gravel);

            BuildYard(yard);
            var keys = Pin("Ring of transport keys", yard, P(9.5f,1.02f,29.7f), amber);
            Box("Key desk", yard, P(9.5f,.44f,30.15f), P(1.6f,.88f,.83f), timber);
            var conveyor = Panel("Conveyor isolation control", yard, P(6.1f,1.03f,33.75f));
            var packer = Panel("Packer service lockout", yard, P(-8.9f,1.02f,35.7f));
            var packerLight = Box("Packer running lamp", yard, P(-8.9f,1.34f,36.0f), P(.16f,.15f,.13f), amber, false);
            operation.conveyorRollers = rollers.ToArray();
            operation.statusLights = new[] { Box("Conveyor running lamp", yard, P(6.1f,1.55f,33.85f), P(.17f,.18f,.14f), amber, false) };

            var first = Tent(camp, "A. Transport records", "TRANSPORT RECORDS", -6.6f, 48.25f);
            var second = Tent(camp, "B. Permits archive", "PERMITS ARCHIVE", 6.6f, 48.25f);
            var third = Tent(camp, "C. Survey and planning", "SURVEY & PLANNING", -6.6f, 58.75f);
            var fourth = Tent(camp, "D. Dispatch meeting", "DISPATCH MEETING", 6.6f, 58.75f);
            Transform ledger = Document("Confidential transport ledger", first, -6.6f, 48.3f, .97f);
            Transform permits = Document("Illegal felling permits", second, 6.6f, 48.3f, .97f);
            Transform plan = PlanBoard(third);
            var meeting = Pin("Record the conversation", fourth, P(6.6f,1.18f,57.08f), marker);
            Box("Meeting desk", fourth, P(6.6f,.48f,59.85f), P(2.51f,.96f,1.13f), timber);
            operation.meetingAudio = Sound(meeting.gameObject, "DispatchMeeting", .78f, false);
            var retry = Node("Escape checkpoint after evidence", camp, P(6.6f,.09f,56.4f));
            retry.rotation = Quaternion.Euler(0, 180, 0);

            Road(escape,P(14,0,54.7f),P(28,0,54.7f),3.55f,gravel);
            Road(escape,P(28,0,54.7f),P(34.1f,0,53),3.2f,gravel);
            Road(escape,P(34.1f,0,53),P(36.6f,0,49.0f),2.7f,gravel);
            Road(escape,P(36.6f,0,49),P(39.7f,0,44.6f),2.4f,gravel);
            var tentExit = Node("Clear the meeting tent", escape, P(6.6f,.83f,53.9f));
            var innerExit = Pin("Inner emergency opening", escape, P(14f,.83f,54.7f), amber);
            var outerExit = Pin("Outer emergency opening", escape, P(28.6f,.83f,54.7f), amber);
            var woods = Pin("Reach the treeline", escape, P(36.6f,.83f,49f), amber);
            var radio = Radio(escape);
            operation.escapeWaypoints = new[] { tentExit, innerExit, outerExit };
            var siren = Node("Camp alarm", camp, P(0,3.55f,45f));
            operation.alarm = Sound(siren.gameObject, "FortressAlarm", .24f, true);
            operation.alarmLights = new[] { Lamp("Inner exit beacon", escape, P(13.7f,2.8f,54.7f), true),
                Lamp("Yard exit beacon", escape, P(28f,2.9f,54.7f), true),
                Lamp("Camp warning lamp", camp, P(0,4.2f,45.1f), true) };
            foreach (var light in operation.alarmLights) light.enabled = false;
            operation.gates = gates.ToArray();
            operation.bushes = AddBushes(forest, yard, camp);

            Populate(forest, yard, camp, out var driver, out var belt, out var packerOperator);
            mission.workers = personnel.ToArray();
            var lures = mission.animal.lures.ToList();
            lures.Add(Pin("Yard bird lure", yard, P(-2.1f,1.62f,36.5f), marker));
            lures.Add(Pin("Camp bird lure", camp, P(1.5f,1.62f,62.1f), marker));
            mission.animal.lures = lures.ToArray();

            operation.tasks = new[]
            {
                Step(1, Action.Photo, "Photo the cut trees [F]", mission.evidenceSubject),
                Step(1, Action.Photo, "Photo the protected line [F]", proof2),
                Step(1, Action.Photo, "Photo the tagged timber [F]", proof3),
                enterYard,
                Step(2, Action.Take, "Take the transport keys [E]", keys, driver),
                Step(2, Action.ShutDown, "Lock out the conveyor [E]", conveyor, belt),
                new Task { phase = 2, action = Action.ShutDown, label = "Lock out the packer [E]", target = packer,
                    responder = packerOperator, equipmentIndicator = packerLight },
                enterCamp,
                Step(3, Action.Take, "Take the transport ledger [E]", ledger),
                Step(3, Action.Take, "Take the illegal permits [E]", permits),
                Step(3, Action.Read, "Copy the plan on the map board [E]", plan),
                new Task { phase = 3, action = Action.Record, label = "Record the meeting [hold E]", target = meeting, checkpoint = retry },
                Step(3, Action.Escape, "Escape to the treeline", woods),
                Step(3, Action.Extract, "Report at the creek radio [E]", radio)
            };
            MissionOneBuilder.AddRain(operation, mission, forest);
            Lamp("Entry brush lantern", forest, P(-3.6f,2.7f,-8.7f));
            MissionOneModels.ApplyActors(mission);
        }

        private Task Enclosure(Transform root, string name, float half, float south, float north,
            float mainX, float crawlX, int unlock)
        {
            const float hatch = 1.65f;
            const float wide = 4.1f;
            const float wall = 3.6f;
            const float exit = 3.65f;
            const float exitZ = 54.7f;

            HorizontalWall(root, -half, crawlX - hatch/2, south, wall);
            HorizontalWall(root, crawlX + hatch/2, mainX - wide/2, south, wall);
            HorizontalWall(root, mainX + wide/2, half, south, wall);
            HorizontalWall(root, -half, half, north, wall);
            VerticalWall(root, -half, south, north, wall);
            VerticalWall(root, half, south, exitZ - exit/2, wall);
            VerticalWall(root, half, exitZ + exit/2, north, wall);
            Box("Main gate header", root, P(mainX,3.3f,south), P(wide+.35f,.66f,.72f), iron);
            Box("Low opening lintel", root, P(crawlX,2.38f,south), P(hatch+.09f,2.19f,1.58f), timber);
            Box("Emergency gate header", root, P(half,3.26f,exitZ), P(.72f,.68f,exit+.22f), iron);
            Sign(name, root, P(mainX,3.25f,south-.40f), amber, 3.35f);
            Sign("LOW ENTRY", root, P(crawlX,1.57f,south-.86f), marker, 1.48f);
            foreach (float x in new[] { crawlX-hatch/2, crawlX+hatch/2, mainX-wide/2, mainX+wide/2 })
                Box("Gate pillar", root, P(x,1.89f,south), P(.24f,3.82f,.78f), iron);
            Barrier(root, "Locked main gate", P(mainX,1.52f,south), P(wide,3.05f,.39f), unlock);
            Barrier(root, "Locked low entrance", P(crawlX,.61f,south), P(hatch,1.22f,.56f), unlock);
            Barrier(root, "Closed emergency exit", P(half,1.49f,exitZ), P(.39f,3f,exit), 12);
            Lamp(name + " main approach lantern", root, P(mainX+2.03f,2.76f,south-.52f));
            var main = Pin(name + " main gate latch", root, P(mainX-1.30f,1.04f,south-.83f), marker);
            var lower = Pin(name + " low latch", root, P(crawlX,.56f,south-1.01f), marker);
            return new Task { phase = unlock == 4 ? 1 : 2, action = Action.Cross,
                label = unlock == 4 ? "Enter the transport yard [E]" : "Enter the inner camp [E]", target = main,
                alternateTarget = lower, checkpoint = Node(name + " main entry checkpoint", root, P(mainX,.09f,south+2.04f)),
                alternateCheckpoint = Node(name + " low entry checkpoint", root, P(crawlX,.09f,south+2.10f)) };
        }

        private void HorizontalWall(Transform root, float min, float max, float z, float height)
        {
            float center = (min+max)/2;
            float length = max-min;
            Box("Timber perimeter", root, P(center,height/2,z), P(length,height,.48f), timber);
            Box("Dark top rail", root, P(center,height-.13f,z-.26f), P(length,.22f,.10f), iron, false);
            Box("Dark lower rail", root, P(center,1.08f,z-.26f), P(length,.17f,.10f), iron, false);
            for (float x = min + .28f; x < max; x += 2.5f)
                Box("Wall post", root, P(x,height*.51f,z-.24f), P(.22f,height*1.03f,.24f), iron, false);
        }

        private void VerticalWall(Transform root, float x, float min, float max, float height)
        {
            float center = (min+max)/2;
            float length = max-min;
            Box("Timber perimeter", root, P(x,height/2,center), P(.48f,height,length), timber);
            Box("Dark top rail", root, P(x+.24f,height-.13f,center), P(.12f,.22f,length), iron, false);
            for (float z = min+.28f; z < max; z += 2.5f)
                Box("Wall post", root, P(x+.24f,height*.51f,z), P(.24f,height*1.03f,.22f), iron, false);
        }

        private void Barrier(Transform root, string name, Vector3 position, Vector3 size, int unlock)
        {
            GameObject barrier = Box(name, root, position, size, iron);
            barrier.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            gates.Add(new Gate { barrier = barrier, opensAfter = unlock });
        }

        private Transform Tent(Transform parent, string name, string sign, float x, float z)
        {
            Transform root = Node(name,parent,Vector3.zero);
            const float wid = 6.8f;
            const float len = 7.35f;
            const float eave = 2.59f;
            const float rise = 1.19f;
            float front = z-len/2;
            float back = z+len/2;
            Box("Weathered camp floor", root, P(x,.006f,z), P(wid,.054f,len), shade, false);
            Box("Rear canvas panel", root, P(x,eave/2,back), P(wid,eave,.15f), shade);
            foreach (int side in new[]{-1,1})
            {
                Box("Side canvas wall", root, P(x+side*wid/2,eave/2,z), P(.14f,eave,len), canvas);
                Box("Rolled entrance flap", root, P(x+side*2.20f,1.25f,front), P(2.37f,2.50f,.15f), canvas);
                float slope = Mathf.Atan2(rise,wid/2) * Mathf.Rad2Deg;
                var roof = Box("Sloped canvas roof", root, P(x+side*wid/4,eave+rise/2,z), 
                    P(Mathf.Sqrt(wid*wid/4+rise*rise)+.13f,.095f,len+.20f), side == 1 ? shade : canvas, false);
                roof.transform.rotation = Quaternion.Euler(0,0,-side*slope);
                foreach (float end in new[]{front,back})
                    Box("Canvas pole", root, P(x+side*3.31f,1.32f,end), P(.11f,2.65f,.11f), timber,false);
                Box("Entry upright",root,P(x+side*.99f,1.34f,front-.07f),P(.08f,2.68f,.08f),timber,false);
            }
            Box("Canvas ridge seam",root,P(x,eave+rise,z),P(.115f,.106f,len+.22f),shade,false);
            for (int row=0; row<8; row++)
            {
                float f = row / 8f;
                var size = P(wid*(1f-f),rise/8+.012f,.105f);
                float y = eave + (row+.5f)*rise/8f;
                Box("Seamed front gable",root,P(x,y,front+.05f),size,canvas,false);
                Box("Seamed rear gable",root,P(x,y,back-.05f),size,shade,false);
            }
            Sign(sign, root, P(x,2.53f,front-.14f), iron, 2.60f);
            Lamp(name + " lamp",root,P(x,2.46f,front+.62f));
            return root;
        }

        private Transform Document(string name, Transform root, float x, float z, float height)
        {
            Box("Evidence desk", root, P(x,.43f,z+.45f), P(2.03f,.86f,.94f), timber);
            Box("Files and stamps", root, P(x-.57f,.96f,z+.55f), P(.32f,.16f,.27f), shade, false);
            var file = Node(name, root, P(x, height, z + .115f));
            Box("Document packet", file, file.position, P(.38f,.055f,.29f),paper,false);
            Box("Evidence cord",file,P(x,height+.04f,z+.10f),P(.013f,.014f,.25f),amber,false);
            return file;
        }

        private Transform PlanBoard(Transform room)
        {
            const float x = -6.6f;
            const float z = 59.56f;
            Box("Survey board backing",room,P(x,1.33f,z),P(3.48f,1.73f,.18f),timber);
            ApplyPlanArtwork(room);
            return Node("Copy plan at marked board",room,P(x,1.34f,z-.23f));
        }

        internal static void ApplyPlanArtwork(Transform room)
        {
            var ink = Material("Fortress survey plan print", Color.white);
            ink.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "Fortress/SurveyPlan.png"));
            ink.SetFloat("_Smoothness", .17f);
            EditorUtility.SetDirty(ink);
            Shape("Survey plan sheet", PrimitiveType.Quad, P(-6.6f, 1.34f, 59.446f),
                P(3.23f, 1.54f, 1f), ink, room, false);
        }

        private void BuildYard(Transform yard)
        {
            var paint = Material("Loader and vehicle paint", new Color(.78f,.45f,.09f));
            MissionOneBuilder.Vehicle("Yard loader",P(19,0,28),paint,iron,yard);
            MissionOneModels.Vehicle(yard,"Yard loader","Loader",0f);
            for (int i=0; i<3; i++)
            {
                string name = "Hauler " + (i+1);
                MissionOneBuilder.Vehicle(name, P(19+3.9f*i,0,34.4f), paint, iron, yard);
                MissionOneModels.Vehicle(yard,name,"Hauler",180f);
            }
            Box("Conveyor frame",yard,P(6,.73f,34.8f),P(10.8f,1.18f,1.4f),iron);
            MissionOneModels.Equipment(yard,"Conveyor frame","Conveyor",180f);
            for (int i=0; i<16; i++)
            {
                var roller = Shape("Working roller", PrimitiveType.Cylinder, P(1.10f+.65f*i,1.37f,34.8f),
                    P(.29f,.76f,.29f), iron, yard, false);
                roller.transform.rotation = Quaternion.Euler(90,0,0);
                Box("Roller marking",roller.transform,roller.transform.position+Vector3.up*.15f,P(.12f,.04f,1.31f),amber,false);
                rollers.Add(roller.transform);
            }
            Box("Packer machine",yard,P(-8.9f,.65f,37.2f),P(1.6f,1.3f,2.3f),iron);
            MissionOneModels.Equipment(yard,"Packer machine","Generator",180f);
            foreach (var p in new[]{P(-13,0,27.8f),P(-16,0,37),P(1.9f,0,31.1f),P(10.5f,0,39.3f),P(-18,0,48),
                P(17,0,45),P(16.3f,0,51),P(23,0,46.8f),P(-15.2f,0,62),P(19,0,63.5f)})
                MissionOneBuilder.LogStack(p,timber,yard);
            Shelter("Clerks station","LOG INTAKE",yard,-21.1f,34.9f);
            Shelter("Crew rest station","CREW REST",yard,-21.1f,43.3f);
            Shelter("Driver dispatch","DRIVER CHECK-IN",yard,22.2f,42.1f);
        }

        private void Shelter(string name,string title,Transform yard,float x,float z)
        {
            var root = Node(name,yard,Vector3.zero);
            Box("Shelter roof",root,P(x,2.52f,z),P(4.7f,.18f,3.64f),iron);
            Box("Shelter back wall",root,P(x,1.15f,z+1.61f),P(4.36f,2.3f,.18f),timber);
            Box("Counter or rest bench",root,P(x,.49f,z+.64f),P(3.26f,.91f,.65f),timber);
            foreach (float side in new[]{-2f,2f})
                Box("Shelter post",root,P(x+side,1.24f,z-1.6f),P(.14f,2.48f,.14f),iron,false);
            Sign(title,root,P(x,2.45f,z-1.86f),amber,2.60f);
        }

        private BoxCollider[] AddBushes(Transform forest, Transform yard, Transform camp)
        {
            var bushes = new List<BoxCollider>();
            foreach (var p in new[]{P(-5,0,-10),P(-8.0f,0,-3.3f),P(-7.2f,0,10.4f),P(-10.3f,0,17.9f),P(-17.2f,0,21.6f)})
                bushes.Add(MissionOneBuilder.Bush(p,foliage,forest));
            foreach (var p in new[]{P(-7,0,25.9f),P(-19.9f,0,25.8f),P(-12.1f,0,32.7f),P(4.9f,0,31.7f),
                         P(11,0,32f),P(-11.6f,0,39.5f),P(4.2f,0,39.7f)})
                bushes.Add(MissionOneBuilder.Bush(p,foliage,yard));
            foreach (var p in new[]{P(4.2f,0,43.2f),P(-11.7f,0,43.1f),P(-1.95f,0,46.2f),P(2.6f,0,54.2f),P(-1.95f,0,54.8f)})
                bushes.Add(MissionOneBuilder.Bush(p,foliage,camp));
            return bushes.ToArray();
        }

        private void Populate(Transform forest, Transform yard, Transform camp,
            out LoggingWorker driver, out LoggingWorker belt, out LoggingWorker packer)
        {
            for (int i=0; i<24; i++)
                Person("Cutline worker " + (i+1), forest,P(4.6f+(i%6)*2.18f,0,2.1f+(i/6)*4.72f),false,
                    25f+(i%7)*44f,i%3!=0);
            driver = Person("Transport driver",yard,P(12.3f,0,31.5f),false,68f,true);
            belt = Person("Conveyor operator",yard,P(10.9f,0,36.2f),false,50f,true);
            packer = Person("Packer operator",yard,P(-6.3f,0,37.9f),false,55f,true);
            for (int i=0; i<39; i++)
            {
                bool west = i < 18;
                int j = west ? i : i-18;
                Vector3 point = west ? P(-25.45f+(j%3)*2.13f,0,27.1f+(j/3)*3.9f)
                    : P(18.1f+(j%4)*2.27f,0,26.1f+(j/4)*4.78f);
                string role = j%4 == 0 ? "Yard clerk " : j%4 == 1 ? "Resting worker " : "Yard worker ";
                Person(role+(i+1),yard,point,false,west?255:82,j%4>=2);
            }
            for (int i=0; i<10; i++)
            {
                Vector3 p = i<4 ? P(-11.3f+i*7.6f,0,37.8f) :
                    i<7 ? P(-11+i*3.33f,0,69.1f) : P(16.4f+(i-7)*3,0,66.5f);
                Person("Yard guard "+(i+1),yard,p,true,58+(i%3)*39,true);
            }
            for (int i=0; i<32; i++)
            {
                Vector3 p;
                float turn;
                if (i<8)
                {
                    p=P(-11.15f+i*3.09f,0,63.0f); turn=18f;
                }
                else if (i<16)
                {
                    p=P(-12.14f,0,45.9f+(i-8)*2.37f); turn=267f;
                }
                else if (i<24)
                {
                    p=P(12.30f,0,45.9f+(i-16)*2.37f); turn=84f;
                }
                else
                {
                    int j=i-24;
                    p=P(j<4?-16.1f:16.1f,0,46.6f+(j%4)*4.7f); turn=j<4?260f:74f;
                }
                Person("Inner camp guard "+(i+1),camp,p,true,turn,i%4==0);
            }
            Person("Site manager",camp,P(5.83f,0,60.92f),false,5,false,true);
            Person("Dispatch lead",camp,P(7.28f,0,60.92f),false,352,false,true);
        }

        private LoggingWorker Person(string name, Transform root, Vector3 point, bool guard, float yaw, bool patrol, bool manager = false)
        {
            Vector3 advance = Quaternion.Euler(0,yaw,0)*Vector3.forward;
            Vector3[] way = patrol ? new[] { point+advance*1.25f,point } : Array.Empty<Vector3>();
            var jacket = guard ? Material("Unarmed guards rainwear", new Color(.13f,.22f,.26f))
                : Material("Felling worker rainwear", new Color(.64f,.34f,.08f));
            var hat = guard ? Material("Guard cap", new Color(.32f,.40f,.42f))
                : Material("Work crew helmet", new Color(.91f,.62f,.18f));
            var worker = Worker(name,jacket,hat,point,yaw,way);
            worker.transform.SetParent(root,true);
            if (patrol) worker.waypoints[0].parent.SetParent(root,true);
            worker.viewDistance = manager ? 3.7f : guard ? 8.1f : 5.6f;
            worker.viewAngle = guard ? 69f : 52f;
            worker.detectionSeconds = guard ? 2.75f : 3.05f;
            worker.walkSpeed = guard ? 1.96f : 1.38f;
            personnel.Add(worker);
            return worker;
        }

        private void CutStumps(Transform forest)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Art+"CutTimber/Stump.asset");
            var bark = AssetDatabase.LoadAssetAtPath<Material>(Art+"CutTimber/LogBark.mat");
            var grain = AssetDatabase.LoadAssetAtPath<Material>(Art+"CutTimber/CutGrain.mat");
            for(int i=0;i<23;i++)
            {
                float x=1.8f+(i%8)*2.34f;
                float z=9.8f+(i/8)*3.86f+(i%3)*.41f;
                var stump=Shape("Felled tree stump",PrimitiveType.Cylinder,P(x,.17f,z),P(.81f,.16f,.83f),bark,forest,false);
                stump.GetComponent<MeshFilter>().sharedMesh=mesh;
                stump.GetComponent<Renderer>().sharedMaterials=new[]{bark,grain};
            }
        }

        private void TreeEdges(Transform forest,Transform escape)
        {
            var names=new[]{"FieldMaple","TallAlder","SilverBirch","SpreadingOak"};
            for(int i=0;i<34;i++)
            {
                bool west=i<12, east=i>=12&&i<25;
                int j=west?i:east?i-12:i-25;
                Vector3 point=west?P(-36f-(j%3)*2.2f,0,-8+j*6.9f):
                    east?P(37.8f+(j%3)*2.3f,0,-11+j*6.9f):P(-33+(i-25)*8.4f,0,76.2f);
                if(east&&point.z>=42&&point.z<=55) continue;
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Art+"ForestTrees/"+names[i%4]+".prefab");
                var tree=(GameObject)PrefabUtility.InstantiatePrefab(prefab,east?escape:forest);
                tree.transform.SetPositionAndRotation(point,Quaternion.Euler(0,31+i*53,0));
                tree.transform.localScale*=.61f+(i%4)*.083f;
            }
        }

        private Transform Radio(Transform escape)
        {
            var water=Material("Fortress creek water",new Color(.17f,.31f,.34f));
            Road(escape,P(43.6f,0,35),P(42.6f,0,49.5f),3.1f,water);
            Box("Radio station table",escape,P(39.7f,.46f,44.55f),P(1.22f,.92f,.68f),timber);
            Box("Field radio case",escape,P(39.6f,1.025f,44.58f),P(.38f,.20f,.23f),iron,false);
            Box("Field radio antenna",escape,P(39.76f,1.29f,44.62f),P(.025f,.43f,.025f),iron,false);
            Sign("CREEK RELAY",escape,P(39.7f,2.22f,44.41f),marker,1.61f);
            Lamp("Radio lantern",escape,P(39.7f,2.43f,44.45f));
            return Node("Report from the radio",escape,P(39.7f,1.06f,44.93f));
        }

        private Transform Panel(string name, Transform root, Vector3 position)
        {
            Box("Lockout backing stand",root,position+P(0,-.52f,.13f),P(.20f,1.04f,.24f),iron,false);
            Box("Control panel case",root,position+P(0,0,.10f),P(.48f,.42f,.14f),iron,false);
            return Pin(name,root,position,marker);
        }

        private static AudioSource Sound(GameObject root,string asset,float volume,bool loop)
        {
            var source=root.AddComponent<AudioSource>();
            source.clip=AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/ForestRecovery/Audio/{asset}.wav");
            source.volume=volume;
            source.loop=loop;
            source.playOnAwake=false;
            return source;
        }

        private Light Lamp(string name,Transform root,Vector3 point,bool emergency=false)
        {
            Box(name+" fixture",root,point,P(.18f,.14f,.16f),amber,false);
            var lamp=Node(name,root,point+Vector3.down*.15f).gameObject.AddComponent<Light>();
            lamp.type=LightType.Point;
            lamp.color=emergency ? new Color(1f,.23f,.10f) : new Color(1f,.76f,.53f);
            lamp.range=emergency?12f:7.7f;
            lamp.intensity=emergency?4.6f:2.85f;
            return lamp;
        }

        private void Sign(string words,Transform root,Vector3 position,Material color,float width)
        {
            Box(words+" plate",root,position,P(width,.31f,.09f),color,false);
            var letter=Node(words,root,position+Vector3.back*.053f).gameObject.AddComponent<TextMesh>();
            var font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            letter.font=font;
            letter.GetComponent<MeshRenderer>().sharedMaterial=font.material;
            letter.text=words;
            letter.fontSize=64;
            letter.characterSize=.053f;
            letter.anchor=TextAnchor.MiddleCenter;
            letter.alignment=TextAlignment.Center;
            letter.color=Color.white;
            var bounds=letter.GetComponent<MeshRenderer>().bounds.size;
            letter.transform.localScale*=Mathf.Min(1,(width-.14f)/Mathf.Max(.001f,bounds.x),.216f/Mathf.Max(.001f,bounds.y));
        }

        private static void Road(Transform root,Vector3 a,Vector3 b,float width,Material material)
        {
            var middle=(a+b)*.5f;
            middle.y=.008f+root.childCount%6*.0012f;
            Box("Surface trail",root,middle,P(width,.013f,Vector3.Distance(a,b)),material,false)
                .transform.rotation=Quaternion.LookRotation(b-a);
        }

        private static Transform Pin(string name,Transform root,Vector3 p,Material mat)
            => Box(name,root,p,Vector3.one*.21f,mat,false).transform;
        private static GameObject Box(string name,Transform root,Vector3 p,Vector3 size,Material mat,bool collide=true)
            => Shape(name,PrimitiveType.Cube,p,size,mat,root,collide);
        private static Task Step(int phase, Action action, string label, Transform target, LoggingWorker responder=null)
            => new Task { phase=phase,action=action,label=label,target=target,responder=responder };
        private static Transform Node(string name,Transform root,Vector3 position)
        {
            var child=new GameObject(name).transform;
            child.SetParent(root,false);
            child.position=position;
            return child;
        }
        private static Vector3 P(float x,float y,float z)=>new(x,y,z);
    }
}
