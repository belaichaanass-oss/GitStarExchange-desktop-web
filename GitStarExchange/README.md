# GitStarExchange .NET (C# + VB.NET + ASP.NET Core + WinForms + SQL Server LocalDB)

Solution complète **Visual Studio 2026 / .NET 10** reprenant le concept de **GitStarExchange** : vitrine communautaire de dépôts GitHub, système d'échange à crédits (Stars, Watch, Fork, Feedback constructif), campagnes avec budget/remboursement automatique, classement, portefeuille audité et détecteur d'anomalies de croissance.

> **Note éthique & CGU GitHub** : la plateforme met l'accent sur la **découverte de projets** et le **feedback technique constructif** (+3 crédits bonus qualité), avec limite quotidienne anti-abus et score d'anomalie sur les pics artificiels.

---

## Architecture de la solution (`GitStarExchange.sln`)

| Projet | Langage | Rôle |
| --- | --- | --- |
| `GitStarExchange.Contracts` | **C#** | Modèles métier (`Developer`, `RepositoryItem`, `ExchangeCampaign`, `ExchangeAction`, `CreditTransaction`, `RepoMetricSnapshot`), énumérations et DTOs partagés. |
| `GitStarExchange.BusinessEngine` | **VB.NET** (`Option Strict On`) | Cœur métier : barème (`CreditRules`), calcul de crédits & bonus quotidien (`CreditEngine`), anti-abus (`ExchangeValidator`), planification & priorisation (`CampaignPlanner`), réputation & badges (`ReputationCalculator`), analyse de croissance & anomalies (`GrowthAnalyticsService`), validation d'URL GitHub (`GitHubUrlParser`) et hachage PBKDF2 (`PasswordSecurityHelper`). |
| `GitStarExchange.Data` | **C#** | Persistance **Entity Framework Core 10 + SQL Server LocalDB**, seed automatique au premier lancement, client HTTP vers l'API publique GitHub, et script de référence `database/schema.sql`. |
| `GitStarExchange.Web` | **C# (ASP.NET Core)** | API REST (`/api/...`) + interface Web moderne (thème sombre, graphiques SVG, modals, responsive) sur `http://localhost:5080`. |
| `GitStarExchange.Desktop` | **C# (Windows Forms)** | Client Desktop WinForms (thème sombre, graphiques GDI+, `DataGridView`, validation/devis VB.NET locaux) connecté à l'API REST. |
| `GitStarExchange.Tests` | **C# (xUnit)** | Tests unitaires vérifiant l'interopérabilité C# ↔ VB.NET et toutes les règles métier. |

---

## Comptes de démonstration pré-chargés

Au premier lancement, SQL Server LocalDB (`(localdb)\MSSQLLocalDB` / base `GitStarExchangeDb`) est créé et alimenté automatiquement :

| Utilisateur | E-mail | Mot de passe | Rôle | Crédits |
| --- | --- | --- | --- | --- |
| `anas` | `anas@gitstar.local` | `Admin123!` | Admin | 165 |
| `sara` | `sara@gitstar.local` | `Demo12 3!` | Membre | 120 |
| `karim` | `karim@gitstar.local` | `Demo123!` | Membre | 95 |
| `nadia` | `nadia@gitstar.local` | `Demo123!` | Membre | 140 |

---

## Lancer dans Visual Studio 2026

1. Ouvrez `GitStarExchange.sln` dans **Visual Studio**.
2. Faites clic droit sur la solution → **Configurer les projets de démarrage...** → **Plusieurs projets de démarrage** :
   - `GitStarExchange.Web` → **Démarrer**
   - `GitStarExchange.Desktop` → **Démarrer**
3. Appuyez sur **F5** :
   - L'application Web s'ouvre sur `http://localhost:5080`.
   - Le client Desktop WinForms se lance et se connecte automatiquement à `http://localhost:5080`.

### Ou en ligne de commande (.NET CLI)

```powershell
# Démarrer le serveur Web + API REST
dotnet run --project src/GitStarExchange.Web

# Dans un second terminal, démarrer le client Desktop WinForms
dotnet run --project src/GitStarExchange.Desktop

# Exécuter les tests unitaires (C# -> VB.NET)
dotnet test
```

---

## Fonctionnalités clés

- **Inscription / Connexion sécurisée** (PBKDF2-SHA256 en VB.NET + sessions token hashées stockées en SQL Server LocalDB, compatibles cookie Web et Bearer WinForms).
- **Bonus quotidien avec série (streak)** calculé en VB.NET (`10` à `24` crédits/jour).
- **Place d'échange** : recherche, filtres par catégorie/type d'action, liens GitHub, commentaire/review obligatoire pour `Feedback`, bonus qualité (+3 cr si ≥ 60 car.), tentative optionnelle de vérification via l'API publique GitHub.
- **Mes dépôts GitHub** : parsing & normalisation (`GitHubUrlParser.vb`), synchronisation réelle via `https://api.github.com/repos/{owner}/{repo}`, historique sur 14 jours et **détecteur d'anomalies** (`GrowthAnalyticsService.vb`). Un dépôt de démo (`nadia-ai/FlashPromoSample`) illustre l'alerte de pic.
- **Campagnes** : devis temps réel (`CreditEngine.vb`), mise en pause, reprise et annulation avec remboursement automatique du budget restant.
- **Portefeuille & Grand livre** : historique complet et filtrable (`CreditTransaction`).
- **Classement communautaire** : titres de rang et badges attribués par `ReputationCalculator.vb`.
- **Panneau Administration (Web)** : vue SQL LocalDB / moteur VB.NET, dépôts signalés, ajustement manuel de crédits audité.
