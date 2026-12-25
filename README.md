# SENTRIX AI

SENTRIX AI is an anti-cheat system for the open source game [AssaultCube](https://assault.cubers.net/). It records how a player moves, aims and shoots, and a machine learning model checks each session for behavior that looks like cheating. It was a computer science graduation project at Nile University (2026).

## How it works

1. The player signs in to the desktop app and starts the game from it.
2. A modified build of AssaultCube writes telemetry (position, aim speed, shooting, health and so on) to a CSV file.
3. When the game closes, the app sends only the rows of that session to the model API.
4. The API splits the session into windows of 30 rows, builds 112 features and scores each window with XGBoost.
5. The result and the player's stats are saved to Firebase. The player and the admins see them in the app and on the website.
6. After three suspicious sessions in a row, the player is marked for an admin to review. Nobody is banned automatically.

The player screen shows a rank, a K/D graph of the last 20 matches and the match history. The desktop app can also record the match with ffmpeg and cut a short clip around each kill.

## What is in this repo

| Folder | What it is | Built with |
| --- | --- | --- |
| `desktop-app` | Player and admin app | C#, WPF, .NET Framework 4.8 |
| `model-api` | Model and prediction API | Python, FastAPI, scikit-learn, XGBoost |
| `game-mod` | Changes to AssaultCube that record the data | C++ |
| `training` | Notebook that trained and compared the models | scikit-learn, XGBoost, PyTorch |
| `website` | Player stats, leaderboard and admin page | Next.js, TypeScript, Tailwind |
| `firebase` | Database access rules | Firebase Realtime Database |
| `sample-data` | One telemetry file to try the model with | CSV |

## Model results

The notebook in `training` compares eleven approaches on 18 recordings. Whole recordings were kept apart, so no recording is in both the training and the test set. The main results on the test set of 2,297 windows:

| Model | Accuracy | Precision | Recall | F1 |
| --- | --- | --- | --- | --- |
| XGBoost | 0.941 | 0.895 | 0.870 | 0.882 |
| Random forest | 0.940 | 0.891 | 0.870 | 0.881 |
| CNN | 0.932 | 0.882 | 0.844 | 0.863 |
| K-nearest neighbors | 0.929 | 0.846 | 0.880 | 0.863 |
| LSTM | 0.926 | 0.861 | 0.844 | 0.852 |

The API uses XGBoost with a stricter threshold:

| Decision threshold | Accuracy | Precision | Recall | F1 |
| --- | --- | --- | --- | --- |
| Default | 0.941 | 0.895 | 0.870 | 0.882 |
| 0.9979 (used by the API) | 0.836 | 0.982 | 0.364 | 0.531 |

ROC AUC is 0.987. The API uses the strict threshold because accusing a fair player is worse than missing one window. The cost is that it catches only about a third of the cheating windows, so a session is judged on all its windows together: 20% or more flagged windows means "suspicious", any flagged window means "warning".

## Run it

### 1. Model API

Needs Python 3.13.

```bash
cd model-api
pip install -r requirements.txt
uvicorn api_server:app --port 8000
```

Try it from a second terminal:

```bash
pip install requests
python examples/check_api.py http://127.0.0.1:8000 ../sample-data/telemetry.csv
```

Set the `ANTI_CHEAT_API_KEY` environment variable to require a key. Run the tests with `pip install -r requirements-dev.txt` and then `pytest`.

### 2. Firebase

1. Create a Firebase project and turn on Email/Password sign-in and Realtime Database.
2. Paste `firebase/database.rules.json` into the Rules tab of the database and publish it.
3. New accounts are always players. To make an admin, change `users/<uid>/role` to `admin` in the Firebase console.

### 3. Website

```bash
cd website
cp .env.example .env.local
npm install
npm run dev
```

Fill in `.env.local` with your Firebase values first.

### 4. Desktop app

1. Open `desktop-app/SENTRXAI_Dashboard.slnx` in Visual Studio.
2. Copy `AppSettings.example.config` to `AppSettings.local.config` and fill it in.
3. Build and run.

The game is not in this repo. Follow [game-mod/README.md](game-mod/README.md) to build it, then put it in a `Game` folder next to the built `.exe`, with `assaultcube_portable.bat` inside it. For recording, put `ffmpeg.exe` in an `ffmpeg` folder in the same place.

## Known limits

- **The model does not detect cheating with the current game build.** In a test match with an auto-aim player, the highest score was 0.2% and the session was marked clean. The features the model relies on most are the lowest aim speeds in a window, and this build never writes aim speeds below zero. Giving normal play negative aim speeds raised its average score from 0.02% to between 23% and 52%. The likely reason is that fair and cheating sessions were recorded in different formats. The next step is to record both with the same game build and train again.
- The cheating data comes from only three recordings by two players.
- The strict threshold was chosen on the test set, so its numbers are a little optimistic.
- The training recordings are not in this repo, so the notebook shows its saved results but cannot be run again.
- The model was trained on AssaultCube telemetry only.
- The result is sent by the player's own computer, so a skilled cheater could change it. A real product would check matches on a game server.
- A high risk score is a reason for an admin to look at the match. It is not proof.

## Team

SENTRIX AI was a team graduation project. This repo is maintained by [Mohhesam](https://github.com/Mohhesam).

AssaultCube belongs to its own authors and has its own license. This project is not connected to them.
