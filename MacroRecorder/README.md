# Macro Recorder

Application de bureau Windows (C# / WPF / .NET 8) permettant d'**enregistrer une macro de clics souris** (clics gauche/droit/molette avec leur position et leur timing), puis de la **rejouer un nombre de fois configurable** — de 1 répétition à un nombre illimité (boucle jusqu'à arrêt manuel).

## Fonctionnalités

- **Enregistrement global** des clics souris (gauche, droit, milieu) et de la molette, avec position (X, Y) et délai entre chaque action, via un crochet Windows bas niveau (`WH_MOUSE_LL`) — fonctionne même si la fenêtre de l'application n'a pas le focus.
- **Raccourcis clavier globaux** : `F6` démarre/arrête l'enregistrement, `F7` démarre/arrête la lecture, utilisables depuis n'importe quelle fenêtre.
- **Lecture configurable** :
  - Nombre de répétitions personnalisable, ou mode **illimité** (boucle jusqu'à arrêt manuel).
  - Pause additionnelle configurable entre chaque répétition.
  - Multiplicateur de vitesse (x0.5, x1, x2, x5).
- **Liste détaillée des actions enregistrées** affichée dans un tableau (type d'action, position, délai).
- **Sauvegarde / chargement** des macros au format JSON (`*.macro.json`), pour réutiliser une macro plus tard.
- Interface professionnelle : menu, barre d'outils, barre de statut, mise à jour en temps réel de la progression de lecture (boucle en cours, action en cours).

## Prérequis

- Windows 10/11.
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (ou supérieur) pour compiler le projet. Visual Studio 2022 (17.8+) fonctionne également.

> Le projet utilise l'API Windows (`user32.dll`) pour l'enregistrement et le rejeu des clics : il ne peut être compilé/exécuté que sous Windows.

## Compilation et exécution

Depuis un terminal, à la racine du dossier `MacroRecorder` :

```bash
dotnet restore
dotnet build -c Release
dotnet run --project MacroRecorder/MacroRecorder.csproj
```

Ou ouvrez `MacroRecorder.sln` dans Visual Studio et appuyez sur **F5**.

Un exécutable autonome peut être généré avec :

```bash
dotnet publish MacroRecorder/MacroRecorder.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

## Utilisation

1. Cliquez sur **Enregistrer** (ou appuyez sur `F6`) : l'enregistrement démarre.
2. Effectuez vos clics dans n'importe quelle application.
3. Appuyez à nouveau sur **Enregistrer** (ou `F6`) pour arrêter.
4. Choisissez le **nombre de répétitions** (ou cochez **Illimité**), ajustez éventuellement la vitesse et la pause entre boucles.
5. Cliquez sur **Lire** (ou `F7`) pour lancer la lecture ; cliquez à nouveau pour l'arrêter à tout moment.
6. Utilisez le menu **Fichier** pour sauvegarder ou recharger une macro.

## Notes importantes

- Certains antivirus/EDR peuvent signaler les applications qui installent des crochets clavier/souris globaux ou simulent des clics (comportement typique des outils d'automatisation). C'est un faux positif classique pour ce type d'outil légitime ; ajoutez une exception si nécessaire.
- Pour piloter une fenêtre lancée en tant qu'administrateur, Macro Recorder doit lui-même être lancé en tant qu'administrateur (limitation standard de Windows : un processus non élevé ne peut pas envoyer d'entrées à un processus élevé).
- Utilisez cet outil de manière responsable et conformément aux conditions d'utilisation des applications/jeux/sites que vous automatisez.

## Structure du projet

```
MacroRecorder/
├── MacroRecorder.sln
├── MacroRecorder/
│   ├── App.xaml / App.xaml.cs          # Point d'entrée, styles globaux
│   ├── MainWindow.xaml / .cs           # Interface principale (menu, barre d'outils, tableau)
│   ├── app.manifest                    # Manifeste (DPI-aware, niveau d'exécution)
│   ├── Models/
│   │   ├── Macro.cs                    # Une macro (nom + liste d'actions)
│   │   ├── MacroAction.cs              # Une action enregistrée (clic/molette)
│   │   ├── MacroActionType.cs
│   │   ├── MouseButtonType.cs
│   │   └── PlaybackOptions.cs          # Options de lecture (répétitions, vitesse, pause)
│   └── Services/
│       ├── NativeMethods.cs            # Déclarations P/Invoke (user32.dll)
│       ├── MouseHookService.cs         # Enregistrement (crochet souris global)
│       ├── MacroPlaybackService.cs     # Lecture / rejeu des actions
│       └── MacroFileService.cs         # Sauvegarde / chargement JSON
└── README.md
```
