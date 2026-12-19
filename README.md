# UnderWater Controller

Prototype de controller de nage en troisième personne pour une créature marine (Unity 6, URP, Input System).

Modèle hybride :

- **Intention directionnelle 6DOF** : `WASD` définit la direction de nage relative à la caméra, plongée comprise (le pitch caméra compte).
- **Propulsion automatique** : sans input, la créature glisse lentement en avant au lieu de s'arrêter net.
- **Battement** : impulsion type méduse avec temps de recovery.
- **Frein** : immobilisation précise pour observer.
- **Cabrioles** : tonneaux ou saltos pilotés, trajectoire conservée.
- **Corps orienté vers la vitesse**, lissé, pour une sensation vivante.
- **Caméra spring arm** avec retard, auto-alignement sur la vitesse et FOV qui s'ouvre avec celle-ci.

## Contrôles

| Action | clavier / souris | gamepad |
|---|---|---|
| Intention de nage (6DOF caméra-relative) | `WASD` (`ZQSD` en AZERTY) ou flèches | stick gauche |
| Look caméra | souris | stick droit |
| Battement (impulsion) | `Espace` | bouton Sud |
| Frein | `Ctrl` gauche | gâchette gauche |
| Cabriole | `F` ou double-tap sur une direction | bouton Est |

## Démarrage rapide

1. Ouvrir le projet avec Unity 6 (6000.3).
2. Menu **Tools > Underwater Controller > Create Swimmer Demo** : génère le blockout de test et branche la caméra.
3. Lancer la scène.

Le blockout (re-généré à chaque appel du menu, après suppression de l'ancien) :

- **Créature** `SeaCreature` : root avec `Rigidbody` + `BoxCollider` + `SwimController`. Si `Assets/Meshes/Avatar.fbx` existe, son instance (`AvatarModel`) est utilisée avec `SwimSecondaryMotion` ; sinon silhouette de primitives de secours (corps, museau, ailerons, queue).
- **Environnement** `Greybox` : sol, piliers et rocher de hauteurs variées, arche à traverser, trois anneaux carrés (`GateA/B/C`) à différentes profondeurs et orientations (dont un horizontal à plonger), sphères flottantes de repère.
- Caméra : `SwimCameraRig` en distance 7, hauteur 0.5.

Installation manuelle équivalente :

- Créature : `Rigidbody` (gravité désactivée, rotation figée) + `SwimController`. Assigner `cameraTransform` avec la caméra.
- Caméra : composant `Camera` + `SwimCameraRig`, assigner `target` (la créature) et `swimmer`.

## Réglages

Les paramètres sont exposés dans l'Inspector du `SwimController` et du `SwimCameraRig`.

| Paramètre | Effet |
|---|---|
| `waterDrag` | Traînée de l'eau (linearDamping du Rigidbody). Vitesse terminale ≈ `swimAcceleration / waterDrag`. |
| `swimAcceleration` | Accélération de nage quand il y a une intention. |
| `glideAcceleration` / `glideSpeed` | Propulsion automatique au repos. |
| `maxSpeed` | Plafond de vitesse. |
| `brakeDeceleration` | Force de freinage. |
| `burstSpeed` / `burstCooldown` | Impulsion du battement et recovery. |
| `turnSpeed` | Rapidité d'orientation du corps vers la vitesse. |
| `flipDuration` / `flipImpulse` | Durée et impulsion des cabrioles. |
| `followSharpness` | Retard de la caméra. |
| `autoAlignSpeed` / `autoAlignDelay` | Auto-alignement de la caméra sur la vitesse. |
| `speedFovAdd` | Ouverture de FOV avec la vitesse. |

Pour une créature "gracile" : `waterDrag` élevé, `swimAcceleration` faible, `turnSpeed` faible.
Pour une créature "rapide" : `waterDrag` faible, `swimAcceleration` et `burstSpeed` élevés.

## Secondary motion (tentacules / ailes)

`SwimSecondaryMotion` (ajouté automatiquement sur la créature quand l'avatar FBX est présent) anime les bones en retard :

- Détection automatique via le `SkinnedMeshRenderer` : les bones dont le nom suit `Préfixe_NNN` (ex. `TentacleRT_001`, `LargeWingL_003`) sont groupés par préfixe et triés par index. Préfixes détectés par défaut : `Tentacle`, `TinyWing`, `LargeWing` (modifiable dans `boneNamePrefixes`).
- Chaque bone a un ressort (rigidité / amortissement) qui le fait traîner à l'opposé des accélérations et rotations du corps, avec un poids croissant vers la pointe.
- Une ondulation idle en sinusoïde décale les bones le long de la chaîne pour l'effet méduse au ralenti.

| Paramètre | Effet |
|---|---|
| `stiffness` / `damping` | Réactivité et amortissement du retard |
| `maxLagAngle` | Angle de retard maximal |
| `accelerationInfluence` / `angularInfluence` | Réaction aux accélérations linéaires / angulaires |
| `waveAmplitude` / `waveSpeed` / `waveAxis` | Ondulation idle (axe local 0=X, 1=Y, 2=Z) |

Pas d'`Animator` sur ces bones pour l'instant : le script écrit leurs rotations locales.

## Notes techniques

- Écrit pour Unity 6 (`Rigidbody.linearVelocity`, `linearDamping`).
- Le projet est configuré sur le **nouveau Input System** (`activeInputHandler: 1`) ; les entrées sont lues directement via `Keyboard` / `Mouse` / `Gamepad` dans `SwimInput.cs`, sans dépendance à l'asset `InputSystem_Actions`.
- Le contrôle de rotation passe par `MoveRotation` avec `freezeRotation` : aucun torque physique ne vient concurrencer l'orientation.
