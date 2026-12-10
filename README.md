# GBNews_PRJ2

GBNews_PRJ2 est une application web de gestion de données, inspirée du flux DPRM (*Data Product Refined Management*). Elle permet de récupérer des données depuis des API web, de les transformer en jeux de données réutilisables, puis de les exporter. L’application est développée en C# avec ASP.NET Core Razor Pages et SQLite.

## Fonctionnalités

- **Comptes et espaces de travail** : inscription, connexion et gestion des espaces de travail de chaque utilisateur.
- **Acquisition** : création, modification et exécution de requêtes HTTP vers des API; les réponses sont enregistrées et les tableaux JSON sont affichés séparément.
- **Transformation** : travail sur les tableaux acquis ou dérivés; jointures internes et gauches, filtres, agrégations (`SUM`, `AVG`, `COUNT`, `MIN`, `MAX`) et calculs de séries (opérations arithmétiques, somme cumulée, moyenne mobile et différence avec la ligne précédente).
- **Données préservées** : chaque transformation est enregistrée comme un nouveau jeu de données; les réponses d’acquisition d’origine restent intactes.
- **Exploitation** : export du jeu transformé le plus récent, ou à défaut de la dernière acquisition, en JSON, XML ou CSV.
- **Interface** : navigation en trois étapes — Acquisition, Transformation et Exploitation — avec une palette sobre.

## Technologies

- C# et .NET 10 / ASP.NET Core Razor Pages
- ASP.NET Core Identity pour les comptes et l’authentification
- Entity Framework Core avec SQLite
- HTML et CSS

## Structure du projet

- `Pages/` : pages Razor, interface et logique serveur.
- `Data/` : modèles, contexte Entity Framework et initialisation du schéma DPRM.
- `App_Data/` : base de données SQLite locale (`gbnews.db`, créée au démarrage si nécessaire).
- `wwwroot/` : feuilles de style et autres ressources statiques.
- `Program.cs` : configuration des services, de l’authentification, de SQLite et du pipeline HTTP.
- `GBNews_PRJ1.csproj` : configuration du projet et dépendances .NET.

## Prérequis

- SDK .NET 10
- Accès réseau pour exécuter des requêtes vers des API externes

## Installation et lancement

Depuis un terminal :

```bash
git clone https://github.com/ossvaultdev/GBNewsPRJ2.git
cd GBNewsPRJ2
dotnet restore
dotnet run
```

Ouvrez l’adresse locale indiquée dans le terminal. Au premier lancement, l’application crée la base SQLite et les tables nécessaires. Les paramètres de connexion SQLite se trouvent dans `appsettings.json`; le chemin par défaut est `App_Data/gbnews.db`.

Pour compiler le projet sans le lancer :

```bash
dotnet build
```
