# PC Trainer — Core (package commun)

Package obligatoire : il contient tout le code partagé par les 4 ateliers et le menu principal.

## Installation (Unity 6, projet 3D URP ou Built-in)

1. Importez **PCTrainer_0_Core.unitypackage** (double-clic, ou glisser-déposer dans la fenêtre *Project*), puis **Import**.
2. Si Unity propose d'installer **Input System** / **AI Navigation**, cliquez sur **Installer**.
   Si Unity demande d'activer le nouvel Input System, acceptez et laissez Unity redémarrer.
3. Importez ensuite les packages des scènes (1 à 4), dans n'importe quel ordre.
4. Unity propose de **construire les scènes** : cliquez sur **Construire**.
   (Sinon : menu **PC Trainer > Construire toutes les scènes**.)
5. Ouvrez `Assets/PCTrainer/Generated/Scenes/00_MainMenu` et appuyez sur **Play**.

Astuce pour la séance : menu principal > *Paramètres* > **Débloquer tous les ateliers (démo)**.

## Commandes

| Touche | Action |
|---|---|
| ZQSD / WASD | Se déplacer (Maj : courir, Espace : sauter) |
| Souris | Regarder |
| Clic gauche | Prendre / lâcher un objet |
| R ou molette | Tourner l'objet tenu |
| F | Lancer l'objet tenu |
| E | Interagir (maintenir E pour la pâte thermique) |
| Clic droit | Utiliser l'outil (scanner, multimètre...) |
| 1 / 2 / 3 | Changer d'outil |
| Tab | Tableau de supervision (data center) |
| Échap | Pause |

## Remplacer les formes primitives par de vrais modèles 3D

Menu **PC Trainer > Ouvrir la bibliothèque de modèles 3D** (`Assets/PCTrainer/PrefabLibrary.asset`).
Chaque ligne (*Desk*, *Shelf*, *Chair*, *CPU*, *GPU*, *Forklift*, *ServerRackShell*...) accepte un modèle FBX ou un prefab.
Glissez votre modèle dans le champ **Prefab**, puis reconstruisez les scènes : le modèle est automatiquement
mis à la bonne taille et placé. Un champ vide = formes primitives.
Les colliders importants (sockets, racks, établi...) sont générés à part : changer un modèle ne casse pas le gameplay.

Sources gratuites conseillées : Kenney *Furniture Kit* (CC0), NullSys *Simple PC Parts* (itch.io), Quaternius / KayKit (CC0).

## PNJ animés (personnage en T-pose)

**Méthode automatique (recommandée)** : importez `PCTrainer_5_PNJ.unitypackage` (Remy, Ch33, Ch42), puis répondez **Oui**
à « Personnages PNJ détectés » (ou menu **PC Trainer > PNJ > Configurer automatiquement les PNJ**).
Les rigs passent en Humanoid, 6 animations sont générées par code (`NpcAnimationBaker` : Idle, Walking, Talking,
Pointing, Typing, Waving), l'Animator Controller est créé, puis les scènes sont reconstruites.
Variantes : Karim = modèle 1, Sonia = modèle 2, Rania = modèle 3, clients = au hasard.

**Méthode manuelle (animations Mixamo)** :

1. **PC Trainer > PNJ > Créer les dossiers PNJ**.
2. Mettez le personnage (FBX) dans `Assets/PCTrainer/NPC/Models/` : le rig passe automatiquement en **Humanoid**.
3. Sur mixamo.com : envoyez le personnage (auto-rig si nécessaire), téléchargez les animations
   **Idle, Walking, Talking, Pointing, Typing, Waving** en *FBX for Unity*, **Without Skin**, et cochez **In Place** pour Walking.
4. Mettez ces FBX dans `Assets/PCTrainer/NPC/Animations/`.
5. **PC Trainer > PNJ > Créer l'Animator Controller**.
6. Sélectionnez le FBX du personnage, puis **PC Trainer > PNJ > Utiliser le modèle sélectionné pour les PNJ**.
7. Reconstruisez les scènes.

Paramètres de l'Animator : `Speed` (float, vitesse du NavMeshAgent), `Talk`, `Point`, `Wave` (triggers), `Working` (bool).
En attendant, les PNJ utilisent un corps provisoire animé par code (`NpcProceduralAnimator`).

## Architecture

| Dossier | Contenu |
|---|---|
| `Runtime/Player` | `FirstPersonController`, `PlayerInteractor` (raycast + invite), `Grabber` (prise physique), `ToolBelt` |
| `Runtime/Interaction` | `Socket` (emplacement + snap), `Grabbable`, `SceneDoor`, `Button3D`, `RecycleBin`, `PartDispenser`, `CableConnector`, `ShopTerminal` |
| `Runtime/NPC` | `NpcAgent` (NavMeshAgent + Animator), `NpcProceduralAnimator`, `NavMeshBootstrap` |
| `Runtime/Managers` | `GameManager` (sauvegarde JSON, crédits), `SceneLoader` (chargement async), `LevelDirector` (base des 4 ateliers), `Sfx`, `Upgrades` |
| `Runtime/UI` | `HudController`, `MainMenuController`, `PauseMenuController`, `UIState` |
| `Resources/UI` | `HUD.uxml`, `MainMenu.uxml`, `PauseMenu.uxml`, `LoadingScreen.uxml`, `PCTrainer.uss` |
| `Resources` | `PCTrainerControls.inputactions` (Input System) |
| `Editor` | Constructeur de scènes (`PCTBuild`, `Props`), bibliothèque de modèles, outils PNJ |

Les commentaires `[PHYSIQUE]`, `[COLLISIONS]`, `[TRANSFORMATIONS]`, `[RECHERCHE GO]`, `[INSTANTIATE / DESTROY]`,
`[INPUT]`, `[AI NAVIGATION]`, `[UI]`, `[ANIMATION]` dans le code indiquent où chaque notion du cours est utilisée.

## En cas d'erreur

Copiez le message de la Console Unity (le premier en rouge) et envoyez-le : il sera corrigé.
