# Noms des monstres — investigation et portage 0.1.8

L'ancien overlay ne lit pas une chaîne de caractères contenant le nom du
monstre. Il obtient un identifiant et utilise des tables locales :

- `Models/Collections/MonsterNames.cs` : dictionnaire `MonsterNameID` ;
- `Models/Collections/Monsters.cs` : autre dictionnaire de noms ;
- `ViewModels/Windows/AddressModel.cs` : `DetermineMonsterName`,
  `GetAlternateMonsterName`, `GetMonsterName`, puis corrections contextuelles ;
- `Models/Addresses/AddressModelRainFrontier.cs` : identifiants obtenus par
  `RainLoadedMonsterReader.ReadId`, également utilisé par la nouvelle application.

Les trois noms alternatifs indépendants du rang sont Teostra (65), Doragyurosu
(95), Odibatorasu (106). D'autres branches utilisent `RankBand()` pour distinguer,
par exemple, Pariapuria/Thirsty Pariapuria, Mi Ru/Shifting Mi Ru, Zinogre/Howling
Zinogre ou Elzelion/Burning Freezing Elzelion. Duremudira et certaines quêtes
reçoivent encore des corrections dédiées dans l'ancien modèle.

La nouvelle version reprend la table `MonsterNames.cs` sans ses dépendances UI,
base de données, illustrations ou services externes. La copie est conservée sous
`RainOverlay.Core/Catalog/LegacyMonsterNames.cs`, avec son attribution MIT.
SHA-256 du fichier source copié :
`D625954BC2FEE54E8D01349EF2882FDB09F4CE3EBC14DC5C1D3E31E99DC401D3`.

`MonsterNameCatalog` fournit le nom pour l'identifiant déjà présent dans
l'instantané. Le lecteur mémoire reste inchangé. Les valeurs absentes, `UNK`,
`Dummy` et l'identifiant nul ne sont pas traités comme des noms de monstre.
Les six identifiants dépendant du rang restent sous leur numéro : aucune
variante n'est choisie sans données contextuelles validées. `UNKNOWN` à l'ID 100
est conservé comme libellé du catalogue, distinct des entrées `UNK`.

Exemples littéraux de l'ancienne table : 94 Dyuragaua, 141 Toridcless,
142 Gasurabazura, 149 Berserk Raviente. Ce sont des associations du catalogue
historique, sans reconnaissance visuelle ni garantie sur des remappages privés
éventuels de Rain. Les noms translittérés sont conservés sans traduction inventée.

Le nom remplace le libellé numérique dans l'en-tête du widget PV. Si aucun nom
fiable n'est disponible, l'identifiant reste affiché. Les variantes de rang et
les corrections spéciales de quête ne sont pas portées avec des offsets non validés.
L'ancien projet et ses données ne sont pas modifiés. Aucun lancement ou test sur
le jeu n'est nécessaire à la résolution locale des noms.
