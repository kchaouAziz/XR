using System.Collections.Generic;
using System.Collections;
using System;
using PCTrainer;
using UnityEngine;

namespace PCTrainer.Atelier
{
    /// <summary>
    /// Scene 1 — Assembly workshop. Step-by-step PC build guided by the instructor NPC.
    /// Concepts: [AI NAVIGATION] instructor, [RECHERCHE GO] FindWithTag / FindGameObjectsWithTag,
    /// [INSTANTIATE / DESTROY] replacement boxes, [UI] checklist / gauges, [COLLISIONS] sockets & damage.
    /// </summary>
    public class AtelierDirector : LevelDirector
    {
        [Serializable]
        public class Station
        {
            public PartType type;
            public Transform point;
        }

        [Header("Instructor")]
        public NpcAgent instructor;
        public Transform benchPoint;
        public List<Station> stations = new List<Station>();

        [Header("Sockets (in assembly order)")]
        public Socket motherboardSocket;
        public Socket cpuSocket;
        public Socket coolerSocket;
        public Socket ramSocket1;
        public Socket ramSocket2;
        public Socket gpuSocket;
        public Socket psuSocket;

        [Header("Mechanics")]
        public ThermalPaste paste;
        public CpuThermals thermals;
        public Button3D powerButton;

        [Header("Replacements")]
        public PartBox boxTemplate;
        public Transform deliveryPoint;
        public List<PCPart> partTemplates = new List<PCPart>();

        enum Step { Briefing, Motherboard, CPU, Paste, Cooler, RAM, GPU, PSU, Power, Done }

        static readonly string[] Labels =
        {
            "Écouter le formateur",
            "Installer la carte mère",
            "Installer le CPU (triangle doré aligné)",
            "Appliquer la pâte thermique",
            "Monter le ventirad",
            "Installer les 2 barrettes de RAM",
            "Installer la carte graphique",
            "Installer l'alimentation",
            "Démarrer le PC : test de chauffe",
        };

        const string Instructor = "Karim (formateur)";

        Step step;
        Transform player;
        float startTime;
        bool redoPaste;

        protected override void Start()
        {
            base.Start();
            startTime = Time.time;

            // [RECHERCHE GO] find the player by tag, list every socket of the scene by tag
            player = GameObject.FindWithTag("Player").transform;
            var allSockets = GameObject.FindGameObjectsWithTag("Socket");
            Debug.Log($"[Atelier] {allSockets.Length} emplacements trouvés dans la scène.");

            foreach (var s in Sockets())
            {
                s.active = false;
                s.Inserted += OnInserted;
            }
            paste.Changed += OnPasteChanged;
            powerButton.interactable = false;
            powerButton.Pressed += OnPower;
            PCPart.AnyDamaged += OnPartDamaged;

            AddScore(0);
            Hud.SetChecklist(Labels, 0);
            Hud.SetObjective("Votre formateur arrive. Écoutez ses consignes.");
            StartCoroutine(Intro());
        }

        void OnDestroy() => PCPart.AnyDamaged -= OnPartDamaged; // static event: always unsubscribe

        IEnumerable<Socket> Sockets()
        {
            yield return motherboardSocket; yield return cpuSocket; yield return coolerSocket;
            yield return ramSocket1; yield return ramSocket2; yield return gpuSocket; yield return psuSocket;
        }

        void Update()
        {
            if (step == Step.Done) return;
            int s = Mathf.FloorToInt(Time.time - startTime);
            Hud?.SetStat("time", $"Temps : {s / 60:00}:{s % 60:00}");
        }

        // ------------------------------------------------------------------ intro
        IEnumerator Intro()
        {
            yield return new WaitForSeconds(0.6f);
            Vector3 toNpc = instructor.transform.position - player.position;
            toNpc.y = 0f;
            Vector3 meet = player.position + toNpc.normalized * 1.6f;
            bool moving = instructor.MoveTo(meet, Briefing);
            if (!moving) Briefing();
        }

        void Briefing()
        {
            instructor.FaceTowards(player.position);
            instructor.PlayGesture(NpcGesture.Talk, 8f);
            Hud.Dialogue(Instructor, new[]
            {
                "Bienvenue à l'atelier d'assemblage ! Je suis Karim, je vais vous guider.",
                "Aujourd'hui vous assemblez un PC complet, étape par étape, sur l'établi au centre.",
                "Les pièces sont dans les cartons sur la table de gauche : [E] pour ouvrir un carton.",
                "Clic gauche pour prendre ou lâcher une pièce, R ou la molette pour la tourner, F pour la lancer.",
                "Les emplacements qui brillent en bleu attendent une pièce. Lâchez la pièce juste au-dessus.",
                "Attention : un composant qui tombe ou qui est lancé trop fort est endommagé !",
            }, () => SetStep(Step.Motherboard));
        }

        // ------------------------------------------------------------------ steps
        void SetStep(Step s)
        {
            step = s;
            Hud.SetChecklist(Labels, (int)s);
            switch (s)
            {
                case Step.Motherboard:
                    motherboardSocket.active = true;
                    Guide(PartType.Motherboard, "Commencez par la carte mère : posez-la à plat au fond du boîtier.");
                    break;
                case Step.CPU:
                    motherboardSocket.allowRemoval = false;
                    cpuSocket.active = true;
                    Guide(PartType.CPU, "Le CPU ne rentre que dans un sens : alignez son triangle doré avec celui du socket (touche R).");
                    break;
                case Step.Paste:
                    cpuSocket.allowRemoval = false;
                    paste.Enable();
                    Guide(null, "Regardez le CPU et maintenez [E] pour déposer la pâte thermique. Une petite noisette suffit !");
                    break;
                case Step.Cooler:
                    coolerSocket.active = true;
                    Guide(PartType.Cooler, "Posez le ventirad sur le CPU. Vous pouvez encore ajouter de la pâte avant.");
                    break;
                case Step.RAM:
                    coolerSocket.allowRemoval = false;
                    paste.Lock();
                    ramSocket1.active = true;
                    ramSocket2.active = true;
                    Guide(PartType.RAM, "Insérez les deux barrettes de RAM dans les slots à droite du CPU.");
                    break;
                case Step.GPU:
                    ramSocket1.allowRemoval = false;
                    ramSocket2.allowRemoval = false;
                    gpuSocket.active = true;
                    Guide(PartType.GPU, "La carte graphique se place dans le long slot PCIe, devant le CPU.");
                    break;
                case Step.PSU:
                    gpuSocket.allowRemoval = false;
                    psuSocket.active = true;
                    Guide(PartType.PSU, "Dernière pièce : l'alimentation, dans le coin droit du boîtier.");
                    break;
                case Step.Power:
                    psuSocket.allowRemoval = false;
                    coolerSocket.allowRemoval = false;
                    paste.Lock();
                    powerButton.interactable = true;
                    Guide(null, "Tout est en place ! Appuyez sur le bouton d'alimentation du boîtier pour lancer le test de chauffe.");
                    break;
            }
            Hud.SetObjective(s < Step.Done ? Labels[(int)s] : "Terminé !");
        }

        void Next() => SetStep(step + 1);

        /// <summary>The instructor walks to the right place and points at it. [AI NAVIGATION]</summary>
        void Guide(PartType? type, string line)
        {
            Transform target = benchPoint;
            if (type.HasValue)
            {
                var st = stations.Find(x => x.type == type.Value);
                if (st != null && st.point) target = st.point;
            }
            instructor.MoveTo(target.position, () =>
            {
                instructor.FaceTowards(target.position + target.forward);
                instructor.PlayGesture(NpcGesture.Point, 3f);
            });
            Hud.Say(Instructor, line, 7f);
        }

        void OnInserted(Socket s, PCPart p)
        {
            bool advance =
                (step == Step.Motherboard && s == motherboardSocket) ||
                (step == Step.CPU && s == cpuSocket) ||
                (step == Step.Cooler && s == coolerSocket) ||
                (step == Step.RAM && ramSocket1.IsFilled && ramSocket2.IsFilled) ||
                (step == Step.GPU && s == gpuSocket) ||
                (step == Step.PSU && s == psuSocket);
            if (!advance) return;

            Sfx.Good();
            Hud.Toast($"{p.DisplayName} installé(e) !", ToastKind.Success);
            if (step == Step.Cooler && redoPaste) { redoPaste = false; SetStep(Step.Power); return; }
            Next();
        }

        void OnPasteChanged(float amount)
        {
            if (step == Step.Paste && amount >= 0.08f) SetStep(Step.Cooler);
        }

        // ------------------------------------------------------------------ power-on test
        void OnPower()
        {
            if (step != Step.Power || thermals.Running) return;
            powerButton.interactable = false;
            Hud.SetObjective("Test de chauffe en cours... surveillez la température.");
            Hud.Say(Instructor, "Voyons si le refroidissement tient la charge...", 4f);
            thermals.RunTest(paste.Quality, coolerSocket.Current, OnTestDone);
        }

        void OnTestDone(bool ok, float temp)
        {
            if (ok)
            {
                AddScore(Mathf.RoundToInt(paste.Quality * 20f));
                if (Time.time - startTime < 300f) AddScore(10);
                step = Step.Done;
                Hud.SetChecklist(Labels, Labels.Length);
                instructor.MoveTo(player.position + (instructor.transform.position - player.position).normalized * 1.5f, () =>
                {
                    instructor.FaceTowards(player.position);
                    instructor.PlayGesture(NpcGesture.Wave, 3f);
                });
                Hud.Say(Instructor, $"Bravo ! {temp:0} °C sous charge, c'est parfait. Direction l'entrepôt !", 7f);
                CompleteLevel(60);
                return;
            }

            AddScore(-15);
            Sfx.Alarm();
            Hud.Toast($"Surchauffe : {temp:0} °C !", ToastKind.Error, 4f);
            Hud.Say(Instructor, "Surchauffe ! La pâte thermique n'était pas bien dosée. On retire le ventirad et on recommence.", 8f);

            // Take the cooler off, wipe the paste, go back to the paste step.
            coolerSocket.allowRemoval = true;
            var cooler = coolerSocket.Release();
            if (cooler) cooler.Body.AddForce(new Vector3(0.6f, 2.2f, -0.8f), ForceMode.VelocityChange);
            coolerSocket.active = false; // re-enabled once the new paste is applied
            paste.ResetPaste();
            redoPaste = true;
            SetStep(Step.Paste);
        }

        // ------------------------------------------------------------------ damage → replacement
        void OnPartDamaged(PCPart p)
        {
            AddScore(-10);
            var template = partTemplates.Find(t => t && t.type == p.type);
            if (template == null || boxTemplate == null) return;

            // [INSTANTIATE] a new box appears on the delivery table
            Vector3 offset = new Vector3(UnityEngine.Random.Range(-0.2f, 0.2f), 0f, UnityEngine.Random.Range(-0.3f, 0.3f));
            var box = Instantiate(boxTemplate, deliveryPoint.position + offset, deliveryPoint.rotation);
            box.partTemplate = template;
            box.gameObject.SetActive(true);
            box.RefreshLabel();
            Hud.Toast($"Une pièce de rechange ({PartSpecs.ShortName(p.type)}) a été livrée sur la table de livraison. Jetez la pièce abîmée au recyclage.", ToastKind.Warning, 5f);
            Hud.Say(Instructor, "Doucement ! Les composants sont fragiles.", 3f);
        }
    }
}
