# Diagnostic court du DPS

Outil distinct de l'overlay, utilisant les lecteurs de RainOverlay.Core.
Ne lancer que sur demande explicite de l'utilisateur :

```powershell
.\.tools\sdk10\dotnet.exe build tools\RainCombatCheck -c Release
.\.tools\sdk10\dotnet.exe tools\RainCombatCheck\bin\Release\net10.0\RainCombatCheck.dll --capture-30s
```

Sans cet argument exact, il affiche seulement l'aide. La capture dure au plus
30 secondes après la découverte du moteur. Elle refuse plusieurs clients,
les signatures inconnues et les accès refusés, sans tentative administrateur.
La fermeture du client ou une signature invalidée arrête la capture.

Les journaux sont créés sans écrasement dans
`%LOCALAPPDATA%\RainOverlay\diagnostics`. Aucun réseau. Ils contiennent les
noms de groupe et les données observées : ne pas les publier automatiquement.
L'outil ne lance pas le jeu ni l'overlay, et n'est pas démarré par ce dernier.

`Snapshot` correspond au collecteur réel (confirmation des PV, suivi des
dégâts, attribution prudente). `Evidence` est une lecture ultérieure des
indices de source et compteurs. Les deux ne sont pas atomiques : ne pas
traiter Evidence comme la preuve de l'auteur d'une perte du Snapshot.
Les valeurs de compteur ne sont pas des montants de dégâts validés.

Chaque lancement établit son propre historique partiel. Ses totaux ne sont
pas ceux d'un overlay connecté depuis le début de la quête. L'intervalle
demandé est 50 ms, auquel s'ajoute le temps de lecture et d'écriture ; `At`
permet de mesurer les intervalles réels. Le relevé peut manquer des coups.
