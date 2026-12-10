# GBNews_PRJ1

Application web d'actualités développée avec **C# (.NET 10)**, **Razor Pages** et une base de données **SQLite**, conçue sous Visual Studio Code avec l'assistance de l'IA.

## 🚀 Fonctionnalités
* **Gestion des actualités** : Affichage, consultation et organisation des articles.
* **Persistance des données** : Stockage léger et autonome via une base de données locale **SQLite**.
* **Interface réactive** : Architecture moderne basée sur ASP.NET Core Razor Pages.

## 🛠️ Technologies utilisées
* **Framework** : .NET 10 (ASP.NET Core Razor Pages)
* **Base de données** : SQLite (gérée via Entity Framework Core)
* **Langages** : C#, HTML5, CSS3
* **Éditeur** : Visual Studio Code (développement assisté par IA)

## 📁 Structure du projet
* `Pages/` : Vues Razor (`.cshtml`) et logique serveur associée (`.cshtml.cs`).
* `Data/` : Contexte de base de données (`DbContext`) et modèles d'entités.
* `App_Data/` : Répertoire contenant le fichier de base de données SQLite (`.db`).
* `wwwroot/` : Ressources statiques (CSS, JavaScript, images).
* `Program.cs` : Configuration des services, de la connexion SQLite et du pipeline HTTP.

## ⚙️ Installation et lancement
1. **Cloner le dépôt** :
   ```bash
   git clone https://github.com
   cd GBNews_PRJ1
   ```
2. **Appliquer les migrations (si nécessaire)** :
   ```bash
   dotnet ef database update
   ```
3. **Lancer l'application** :
   ```bash
   dotnet run
   ```
4. Ouvrir le navigateur à l'adresse locale indiquée dans le terminal (généralement `https://localhost:5001` ou `http://localhost:5000`).
