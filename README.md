# UnderWater Controller

Prototype de controller de nage en troisième personne pour une créature marine (Unity 6, URP, Input System).

Modèle **nage directe et fluide**, inspirée d'ABZU et de la locomotion d'une raie manta :

- **Pas de simulation de thrust** : la vitesse cible est lissée (`Vector3.Lerp` exponentiel), avec un léger inertiel
- **Propulsion** sur la right trigger, dans l'axe avant du corps
- **Frein** franc sur la left trigger, qui devient **recul** une fois à l'arrêt
- **Glisse** naturelle au relâchement des commandes
- **Pas de yaw manuel** : tourner émerge du **mix roll + pitch** — on se penche et on plonge/remonte pour tourner, comme une raie manta
- **Sprint** maintenu (bouton sud) : multiplicateur de vitesse
- **Assistance caméra** : pendant la nage, la direction caméra peut orienter l'avatar, avec une influence qui **diminue avec la vitesse** (à haute vitesse, l'inertie domine)
- **Roll limité** à `maxRollAngle` (défaut 90°) ; les **figures** sont déclenchées par des flicks rapides :
- Caméra au stick droit / souris, auto-alignement sur l'orientation du corps, FOV avec la vitesse

## Contrôles

| Action | clavier / souris | gamepad |
|---|---|---|
| Pitch (up = plonge, down = monte) | `W` / `S` (`Z` / `S` en AZERTY) ou flèches | stick gauche vertical |
| Roll left / roll right | `A` / `D` ou flèches | stick gauche horizontal / left & right shoulder |
| Caméra | souris | stick droit |
| Nager en avant | `Shift` gauche (maintenu) | right trigger |
| Freiner / reculer à l'arrêt | `Ctrl` gauche (maintenu) | left trigger |
| Sprint (maintenu) | `Espace` | bouton sud |

**Tourner** : maintiens un roll (pencher) et un pitch (plonger ou remonter) ensemble — la trajectoire se courbe comme celle d'une raie manta.

**Figures (gestes rapides)** :
- **Barrel roll** : flick roll gauche puis roll droite très rapidement (ou l'inverse) — toujours **360°** (`rollFlipAngle`)
- **Looping vertical** : flick pitch avant puis arrière très rapidement (ou l'inverse) — **180° de pitch d'abord** (`flipAngle`), **puis redressement du dessus en Up** pendant `flipLevelDuration` (roll jusqu'à 180° selon l'orientation de départ)
- La direction de la figure suit le **second** flick ; la trajectoire de nage est conservée pendant la figure
- Fenêtre entre les deux flicks : `flipGestureDelay` (défaut 0.25 s), durée de la figure : `flipDuration` (défaut 0.6 s)
- Le roll est bridé à `maxRollAngle` en dehors des figures (et quasi vertical)
- **Redressement auto** : après `rollAutoLevelDelay` secondes sans input roll, le corps revient doucement à l'horizontale à `rollAutoLevelSpeed`
- **Assistance environnement** : guide doucement l'avatar pour éviter les murs et passer à travers les ouvertures
- **Wall U-turn** (option `enableWallUTurn`, défaut false) : à pleine vitesse (`wallUTurnMinSpeed`) et très près d'un mur (`wallUTurnDistance`), déclenche automatiquement le looping vertical + redressement, avec cooldown (`wallUTurnCooldown`) et direction (`wallUTurnDirection`)

## Démarrage rapide

1. Ouvrir le projet avec Unity 6 (6000.3).
2. Menu **Tools > Underwater Controller > Create Swimmer Demo** : génère le blockout de test et branche la caméra.
3. Lancer la scène.

Le blockout (re-généré à chaque appel du menu, après suppression de l'ancien) :

- **Créature** `SeaCreature` : root avec `Rigidbody` + `BoxCollider` + `SwimController`. Si `Assets/Meshes/Avatar.fbx` existe, son instance (`AvatarModel`) est utilisée ; sinon silhouette de primitives de secours. Constantes `AvatarScale` et `AvatarYawOffset` dans `SwimDemoCreator` pour ajuster l'import.
- **Environnement** `Greybox` : sol, piliers et rocher, arche à traverser, trois anneaux (`GateA/B/C`) à différentes profondeurs et orientations, sphères de repère.
- Caméra : `SwimCameraRig` en distance 7, hauteur 0.5.

## Réglages

| Paramètre | Effet |
|---|---|
| `swimSpeed` | Vitesse de nage de base (right trigger à fond) |
| `reverseSpeed` | Vitesse de recul (left trigger à l'arrêt) |
| `sprintMultiplier` | Multiplicateur de vitesse en sprint |
| `swimResponse` | Réactivité de l'accélération de nage (plus grand = plus direct) |
| `glideResponse` | Décélération naturelle au relâchement (plus petit = plus de glisse) |
| `brakeResponse` | Réactivité du frein |
| `pitchSpeed` / `rollSpeed` | Vitesse de rotation aux axes (degrés/seconde au stick à fond) |
| `rotationResponse` | Inertie de la rotation |
| `cameraSteerStrength` | Influence maximale de la caméra sur la direction (0 = désactivé) |
| `cameraSteerSpeed` | Vitesse d'alignement caméra (degrés/seconde à influence maximale) |
| `cameraSteerFullSpeed` | Vitesse à partir de laquelle la caméra n'influence plus la direction |
| `maxRollAngle` | Angle de roll maximal hors figures (défaut 90°, 0 = illimité) |
| `flipGestureDelay` | Fenêtre max entre les deux flicks d'une figure |
| `flipDuration` | Durée d'un barrel roll / looping |
| `flipAngle` | Angle du looping vertical (défaut 180°) |
| `rollFlipAngle` | Angle du barrel roll (défaut 360°, toujours un tour complet) |
| `flipLevelDuration` | Durée du redressement roll après le 180° vertical |
| `enableWallUTurn` | Active le wall U-turn automatique (défaut false) |
| `wallUTurnMinSpeed` / `wallUTurnDistance` | Vitesse et distance de déclenchement du wall U-turn |
| `wallUTurnDirection` / `wallUTurnCooldown` | Direction (1/-1) et cooldown du wall U-turn |
| `rollAutoLevelDelay` | Délai sans input roll avant le redressement auto (0 = désactivé) |
| `rollAutoLevelSpeed` | Vitesse de redressement du roll (degrés/seconde, 0 = désactivé) |
| `envMask` | Mask de collision utilisé par les capteurs |
| `envSenseDistance` | Portée des capteurs |
| `envAvoidDistance` | Distance d'activation de l'anti-mur |
| `envHoleDistance` | Distance de détection des ouvertures |
| `envCone` | Ouverture du cône de capteurs |
| `envAvoidStrength` / `envHoleStrength` | Forces des assistances (0 = désactivé) |
| `envClosingSpeedRef` | Vitesse de fermeture de référence pour l'anti-mur |
| `envSteerSpeed` | Vitesse max de nudge d'orientation (degrés/seconde) |
| `envSmooth` | Lissage temporel des pondérations/directions d'assistance |
| `followSharpness` | Retard de la caméra |
| `rotationSharpness` | Lissage de la rotation caméra |
| `rollFollowSharpness` | Réactivité du suivi du roll (plus petit = plus de retard) |
| `rollFollowMinAngle` | Angle de roll minimal avant que la caméra suive |
| `rollFollowMaxAngle` | Angle au-delà duquel la caméra accélère pour rattraper |
| `rollFollowCatchUpSharpness` | Réactivité de rattrapage au-delà de `rollFollowMaxAngle` |
| `autoAlignSpeed` / `autoAlignDelay` | Auto-alignement de la caméra sur l'orientation du corps |
| `speedFovAdd` | Ouverture de FOV avec la vitesse |
| `invertLeftStickX` / `invertLeftStickY` | Inverser les axes X (roll) / Y (pitch) du stick gauche |
| `invertRightStickX` / `invertRightStickY` | Inverser les axes X (yaw) / Y (pitch) du stick droit (caméra) |

## Assistance environnement

Pendant la nage, un ensemble de 9 rayons dans un cône devant la créature détecte les surfaces :

- **Anti-mur** : si une surface est proche et que la vitesse la ferme, l'avatar reçoit un nudge d'orientation vers la tangente libre (ou le côté le plus dégagé en face) et sa vitesse cible est déviée pour **glisser le long du mur**. La composante de vitesse entrant dans la surface est supprimée à chaque step physics.
- **Guidage des ouvertures** : si des rayons passent (libres) tandis que d'autres sont bloqués, l'ouverture est détectée ; la **vitesse cible** est doucement guidée vers son centre. **Désactivé par défaut** (`enableHoleGuidance = false`) car il bloquait l'avatar ; quand activé, il ne touche **pas** à l'orientation.
- L'assistance environnement a priorité sur l'assistance caméra, et les deux cèdent devant les figures (barrel roll / looping).

## Active / désactive

Tous les bool sont à **true par défaut** (comportement inchangé) et peuvent être toggés à la volée pour tester :

- `SwimController` : `enableCameraAssist`, `enableWallAvoid`, `enableHoleGuidance`, `enableFlipGestures`, `enableRollClamp`, `enableRollAutoLevel`
- `SwimCameraRig` : `enableAutoAlign`, `enableSpeedFov`, `followAvatarRoll` (défaut false), `ignoreBarrelRoll` (défaut true)

## Fluidité / anti-tremblement

- Les rotations (pilotage, caméra, environnement, clamp roll) sont **composées en un seul `MoveRotation` par frame**.
- **Interpolation Rigidbody** activée pour lisser visuellement le mouvement physics.
- Les pondérations et directions des assistances environnement sont **lissées dans le temps** (`envSmooth`, défaut 3) avec hystérésis sur les distances d'activation/désactivation.
- La caméra **slerpe sa rotation** vers la cible (`rotationSharpness`, défaut 6) en plus du lissage de position. Le roll suivi est un **angle caméra explicitement lissé**, appliqué autour de l'axe avant caméra (transition smoothstep, plus de bascule brutale). Le roll du player est **déroulé en continu** (pas de saut à ±180°) et appliqué **après** le lissage de la rotation de base, pour éviter les tours parasites à 180°.
- **Option caméra `followAvatarRoll`** (défaut false) : la caméra suit le roll de l'avatar avec une **transition lissée** (smoothstep entre `rollFollowMinAngle` et `rollFollowMaxAngle`, puis rattrapage via `rollFollowCatchUpSharpness`). Le retard se règle avec `rollFollowSharpness`. `ignoreBarrelRoll` (défaut true) ramène la caméra à l'horizontale pendant la figure 360°.

## Secondary motion (tentacules / ailes)

`SwimSecondaryMotion` est branché sur la créature quand `Assets/Meshes/Avatar.fbx` est utilisé (composant désactivable dans l'Inspector).

Squelette vérifié dans le FBX :

- Armature → Spine1 → Spine2 → Spine3 → 4 chaînes de tentacules de 8 bones (`TentacleRT/LT/RB/LB_001..008`)
- Spine2 → `TinyWingR/L` (5 bones), Armature → `LargeWingR/L` (5 bones), Armature → Neck → Head
- Les bones pointent le long de leur **axe local +Y** vers l'enfant ; la tête de l'avatar pointe vers **-Z** du FBX (d'où `AvatarYawOffset = 180` dans la démo)

Approche : pour chaque bone, une **direction monde cible** blend sa direction de repos avec la direction opposée à la vitesse de l'avatar. Le delta local est lissé avec un retard croissant vers la pointe. Les cibles monde évitent l'enroulement en spirale des rotations locales cumulées. Le **repère parent de chaque bone est lui aussi lissé** : les rotations de l'avatar (roll compris) produisent donc un retard de traînée, pas seulement la vitesse linéaire.

| Paramètre | Effet |
|---|---|
| `followSpeed` | Réactivité globale (plus petit = plus de retard) |
| `delayPerBone` | Retard additionnel par bone |
| `maxAngle` | Déviation monde max d'un bone |
| `speedThreshold` | Vitesse sous laquelle les bones reviennent au repos |
| `strength` | Force du suivi (0 = désactivé) |

## Haptique (rumble basique)

`SwimHaptics` est ajouté sur la créature de démo. Il vibre du côté de la surface quand tu passes **proche et vite** :

- Déclenchement : distance < `hapticSurfaceDistance` et vitesse > `hapticMinSpeed` (pas besoin d'être en collision)
- Intensité : proximité × vitesse (`hapticSpeedReference`) × `hapticStrength`, lissée (`hapticSmooth`)
- Côté gauche/droite via la normale de la surface la plus proche et l'axe droit de l'avatar
- Envoi toutes les `hapticUpdateInterval`, reset à 0 à la désactivation
- `debugHaptics` log le device détecté et l'activation de la vibration ; **F8** déclenche un test rumble de 0.5 s pour vérifier le device

Limites : rumble stéréo basique via `Gamepad.SetMotorSpeeds` sur les devices/plateformes supportés (Xbox Windows, DualShock/DualSense USB). Pas de HD Rumble DualSense, pas de rumble Bluetooth PS ni WebGL.

## Notes techniques

- Écrit pour Unity 6 (`Rigidbody.linearVelocity`).
- Le projet est configuré sur le **nouveau Input System** (`activeInputHandler: 1`) ; les entrées sont lues directement via `Keyboard` / `Mouse` / `Gamepad` dans `SwimInput.cs`.
- `linearDamping` est à 0 : toute la décélération est pilotée par les responses (`glideResponse`, `brakeResponse`).
- La rotation est intégrée localement via `MoveRotation` avec `freezeRotation`, sur les axes pitch (X) et roll (Z) uniquement.
- La caméra est lue indépendamment (`SwimCameraRig`) : stick droit / souris.
