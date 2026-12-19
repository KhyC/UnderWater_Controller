# UnderWater Controller

Prototype de controller de nage en troisième personne pour une créature marine (Unity 6, URP, Input System).

Modèle **vaisseau spatial physiqué** hybride :

- Propulsion sur `Rigidbody` (gravité off, traînée d'eau, inertie)
- **Accélérateur** avant / reverse dans l'axe avant du corps
- **Propulseurs latéraux et verticaux** en appoint, sur les axes locals du corps
- **Frein** pour décélérer franchement
- **Orientation pilotée** : pitch / yaw à la souris ou au stick droit, **roll** sur axes dédiés, avec inertie de rotation
- Caméra chase derrière le corps, auto-alignement sur son orientation, FOV qui s'ouvre avec la vitesse

## Contrôles

| Action | clavier / souris | gamepad |
|---|---|---|
| Accélérateur avant / reverse | `W` / `S` (`Z` / `S` en AZERTY) ou flèches | stick gauche vertical |
| Propulseurs latéraux | `A` / `D` ou flèches | stick gauche horizontal |
| Propulseurs verticaux | `R` / `F` | dpad haut / bas |
| Pitch / yaw | souris | stick droit |
| Roll | `Q` / `E` | shoulders |
| Frein | `Espace` ou `Ctrl` gauche | gâchette gauche |

## Démarrage rapide

1. Ouvrir le projet avec Unity 6 (6000.3).
2. Menu **Tools > Underwater Controller > Create Swimmer Demo** : génère le blockout de test et branche la caméra.
3. Lancer la scène.

Le blockout (re-généré à chaque appel du menu, après suppression de l'ancien) :

- **Créature** `SeaCreature` : root avec `Rigidbody` + `BoxCollider` + `SwimController`. Si `Assets/Meshes/Avatar.fbx` existe, son instance (`AvatarModel`) est utilisée ; sinon silhouette de primitives de secours (corps, museau, ailerons, queue). Constantes `AvatarScale` et `AvatarYawOffset` dans `SwimDemoCreator` pour ajuster l'import.
- **Environnement** `Greybox` : sol, piliers et rocher de hauteurs variées, arche à traverser, trois anneaux carrés (`GateA/B/C`) à différentes profondeurs et orientations, sphères flottantes de repère.
- Caméra : `SwimCameraRig` en distance 7, hauteur 0.5.

Installation manuelle équivalente :

- Créature : `Rigidbody` (gravité désactivée, rotation figée) + `SwimController`.
- Caméra : composant `Camera` + `SwimCameraRig`, assigner `target` (la créature) et `swimmer`.

## Réglages

| Paramètre | Effet |
|---|---|
| `waterDrag` | Traînée de l'eau (linearDamping du Rigidbody) |
| `mainThrust` / `reverseThrust` | Poussée de l'accélérateur avant / reverse |
| `strafeThrust` / `verticalThrust` | Poussée des propulseurs d'appoint |
| `maxSpeed` | Plafond de vitesse |
| `brakeDeceleration` | Force de freinage |
| `pitchSpeed` / `yawSpeed` / `rollSpeed` | Vitesse de rotation aux axes (degrés/seconde au stick à fond) |
| `mouseSensitivity` | Sensibilité de la souris (degrés par pixel) |
| `rotationResponse` | Inertie de la rotation (plus petit = plus de inertie) |
| `followSharpness` | Retard de la caméra |
| `autoAlignSpeed` / `autoAlignDelay` | Auto-alignement de la caméra sur l'orientation du corps |
| `speedFovAdd` | Ouverture de FOV avec la vitesse |

Pour une créature "gracile" : `waterDrag` élevé, thrusts faibles, `rotationResponse` faible.
Pour une créature "rapide" : `waterDrag` faible, thrusts et vitesses de rotation élevés.

## Secondary motion

Le script `SwimSecondaryMotion` (retard des tentacules / ailes) est présent dans le repo mais **non branché** pour le moment : il sera retravaillé.

## Notes techniques

- Écrit pour Unity 6 (`Rigidbody.linearVelocity`, `linearDamping`).
- Le projet est configuré sur le **nouveau Input System** (`activeInputHandler: 1`) ; les entrées sont lues directement via `Keyboard` / `Mouse` / `Gamepad` dans `SwimInput.cs`, sans dépendance à l'asset `InputSystem_Actions`.
- Les thrusts s'appliquent sur les axes locals du corps (avant, droite, haut).
- La rotation est intégrée localement via `MoveRotation` avec `freezeRotation`, lissée pour donner de l'inertie.
