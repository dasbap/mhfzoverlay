# Lancer l'overlay avec les droits administrateur sans confirmation repetee

Depuis PowerShell, a la racine du projet :

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\Install-AdminLauncher.ps1 -ExecutablePath 'C:\chemin\MHFZ_Overlay.exe'
```

Accepter la demande administrateur une seule fois pendant cette configuration.
Ensuite, utiliser le raccourci **MHFZ Overlay (admin)** cree sur le Bureau.
Il lance une tache Windows a la demande, avec les droits administrateur et
dans votre session. Aucun demarrage automatique ni mot de passe enregistre.
Votre compte Windows doit etre administrateur.

L'executable conserve son manifeste `requireAdministrator`. Le lancer directement
affiche donc toujours la confirmation Windows. Utiliser le nouveau raccourci.
Si l'executable change de dossier, relancer la configuration avec son nouveau chemin.
Pour choisir un autre emplacement de raccourci, ajouter `-ShortcutPath 'C:\chemin\Overlay.lnk'`.

Pour annuler, supprimer le raccourci et, dans le Planificateur de taches Windows,
supprimer la tache `MHFZ-Overlay-...` dont l'action correspond a cet executable.

Reference : [principaux et niveaux de privileges des taches Windows](https://learn.microsoft.com/en-us/powershell/module/scheduledtasks/new-scheduledtaskprincipal).
