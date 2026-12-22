# Scène 1 — Atelier d'assemblage

**Objectif** : assembler un PC complet sur l'établi, guidé par Karim (formateur), puis réussir le test de chauffe (< 75 °C).

**Déroulement** : briefing → carte mère → CPU (triangle doré aligné) → pâte thermique (maintenir E) → ventirad → 2 RAM → GPU → alimentation → bouton d'alimentation → test de chauffe. Si la température dépasse 75 °C, le ventirad saute et il faut refaire la pâte.

| Notion du cours | Où / comment | Script |
|---|---|---|
| Physique | Pièces = Rigidbody, prises en main par la vitesse ; cartons qui explosent (`AddExplosionForce`) ; pièce refusée repoussée (`AddForce`) | `Grabber`, `PartBox`, `Socket` |
| Collisions | Emplacements = triggers (`OnTriggerStay`) ; choc trop fort = pièce endommagée (`OnCollisionEnter`, `relativeVelocity`) | `Socket`, `PCPart` |
| Transformations | Snap animé (Lerp position / Slerp rotation), rotation de la pièce tenue (R / molette), orientation du CPU vérifiée (`DeltaAngle`), noisette de pâte qui grossit | `Socket`, `Grabber`, `ThermalPaste` |
| Recherche de GameObjects | `FindWithTag("Player")`, `FindGameObjectsWithTag("Socket")`, raycast + `GetComponentInParent` | `AtelierDirector`, `PlayerInteractor` |
| Instanciation / destruction | Ouverture d'un carton (Destroy + Instantiate), carton de remplacement livré, blobs de pâte, recyclage | `PartBox`, `AtelierDirector`, `ThermalPaste`, `RecycleBin` |
| Entrées utilisateur | Input System : clic, E maintenu, R, molette, F | `GameInput`, `PlayerInteractor` |
| AI Navigation | Le formateur marche vers le joueur puis vers le carton de l'étape en cours et pointe | `NpcAgent`, `AtelierDirector.Guide` |
| UI (UXML) | Checklist, jauge de pâte, jauge de température, dialogues, chrono | `HudController`, `HUD.uxml` |
| Animation | Formateur : marche / parle / pointe / salue | `NpcAgent` (+ Animator) |

Améliorations : *Guide pâte thermique* (affiche la zone idéale 45–70 %).
