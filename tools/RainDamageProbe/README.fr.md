# Sonde Rain DPS

Cette sonde vérifie quelles sources de coups sont visibles sur un client Rain.
Elle ouvre le processus en lecture seule (`0x410`), sans injection et sans écriture
dans le jeu. Par défaut, elle n'effectue aucune communication réseau. Elle enregistre les PV, le nom de la
source lorsqu'elle est lisible, les noms de l'équipe et les résistances observées.
Le fichier JSON reste à côté de l'exécutable jusqu'à ce que son utilisateur le
partage volontairement.

Pour les tests dans une VM locale, l'option explicite `--relay http://ADRESSE_PRIVEE:PORT/JETON/samples`
envoie aussi ces observations au récepteur de l'hôte. Le relais accepte seulement
une adresse IP privée ou de bouclage et n'active aucun accès distant au processus.
Le fichier local continue d'être écrit lorsque le récepteur est indisponible.

1. Extraire entièrement le ZIP dans un dossier accessible en écriture.
2. Laisser Rain Frontier ouvert, puis lancer `RainDamageProbe.exe`.
3. Faire un court relevé où Nymy frappe seul, puis où ads19360 frappe seul.
   Éviter les compagnons, le Halk et les attaques simultanées pour cette comparaison.
4. Arrêter la sonde avec Ctrl+C.
5. Partager le fichier `RainDamage-....jsonl` créé dans le dossier de la sonde.

Les lignes « source lue » sont des observations de diagnostic. Une source absente
reste « INCONNUE ». Ce programme ne reconstitue pas un DPS individuel fiable à
partir des seuls PV synchronisés et ne constitue pas encore un partage en temps réel.

Si la lecture est refusée par Windows, lancer la sonde en administrateur. Lancer
la sonde avant le combat ou avec le jeu en fenêtre évite d'interrompre un combat
par la demande d'autorisation Windows.

Compilation : .NET SDK 6, `dotnet publish -c Release -r win-x86 --self-contained true`.

`RainDamageProbe.exe --roster-check` lit une fois les quatre membres du groupe
avec le lecteur utilise par l'overlay, puis affiche leur nom et leur classification
humain/compagnon. Il permet notamment de verifier les pseudos japonais CP932.
Ne pas declencher de demande administrateur pendant un combat.

## Relevé simultané sur un seul client

`RainDamageProbe.exe --combat-capture --samples 90000` relève les monstres,
les huit emplacements d'acteurs natifs, leurs structures annexes, les descripteurs de frappe,
le contexte de session et les files réseau dans le même journal. Ce mode est
strictement local et refuse `--relay`. Aucun second client n'est nécessaire.
L'intervalle demandé est de 10 ms ; la durée réelle et les limites de chaque
itération sont enregistrées. Les lectures ne forment pas un instantané atomique.

Les blocs mémoire sont enregistrés par différences de 32 octets. Une lecture
impossible invalide la région ; la prochaine lecture réussie est complète.
Le journal reste accessible pendant la capture. Une dernière ligne JSON encore
incomplète peut être ignorée par les analyseurs.

```powershell
python tools/RainDamageProbe/analyze_capture.py CHEMIN_CAPTURE --events nouveaux-evenements.jsonl
python tools/RainDamageProbe/read_network.py CHEMIN_CAPTURE nouveaux-messages.jsonl
python -m unittest discover -s tools/RainDamageProbe -p test_analyze_capture.py
```

Les fichiers de sortie doivent être nouveaux. Pour les anciens relevés de files
sans métadonnées, préciser explicitement la base de moteur utilisée :
`read_network.py ancien.jsonl messages.jsonl --legacy-engine 0x10000000`.
Le décodeur borne les files à leur longueur occupée, vérifie les limites des
messages et distingue `TransportSender` de `RoutedActor`. Aucun des deux ne
constitue une attribution de dégâts. Le scratch du dispatcher ne conserve pas
l'émetteur. Le nombre d'observations ne représente pas un nombre de paquets
unique : le polling peut manquer un message ou le revoir dans plusieurs files.

Les baisses de PV sont des observations THP, potentiellement agrégées. Elles
restent marquées `Unassigned` dans les exports de diagnostic, même lorsqu'un
descripteur fournit un acteur candidat. Les résistances distantes restent brutes
et non validées ; les zéros en ville ne doivent pas déclencher une alerte Zenith.

`RainDamageProbe.exe --replay CHEMIN_CAPTURE` compare hors ligne l'ancien
calculateur, la variante conservatrice pour parties humaines et le chemin
Ice Age (avec l'exception Road solo). Il n'ouvre pas le jeu. En Road, seul
l'emplacement zéro est rejoué, comme dans l'overlay. Les totaux joueurs +
Unassigned doivent rester identiques ; les différences d'attribution ne
prouvent pas pour autant un auteur par coup. Les nouvelles captures incluent
`IceAge` et `IceAgeCoherent` ; les anciennes ne permettent pas de valider ce
chemin. `--ice-age-check --samples 500` est un diagnostic court en lecture seule.

Les captures 0.41.24 ajoutent `Tonfa` : maximum natif décodé, défense,
tables de correspondance des parties, coefficients, cumuls, compteurs
d'explosion et dégâts en attente. Le replay reconnaît les consommations
confirmées dans le total DoT de l'équipe. Les captures sans ces champs ne
permettent pas cette attribution. La somme joueurs + DoT + Unassigned reste
le total des pertes de PV observées, sans ajout de dégâts calculés.

Les relevés Ravi enrichis ajoutent les états `quest-runtime`, `raviente-events`,
`raviente-area`, `session-entity` et `network-authority`, ainsi que les champs
de temps de quête. La région `part-extra-damage-N` conserve les huit montants
du chemin monstre `+D80` → `+4E` (repli moteur `+E800188`), accompagnés de
`ExtraDamageAddress` et `ExtraDamageCoherent`. Ce sont des diagnostics, sans
attribution supplémentaire dans l'overlay. Les montants `+854` et les octets
`+CDE` ne suffisent pas à eux seuls : sources anciennes, coups mélangés,
dégâts annexes et lectures non atomiques doivent être exclus.
