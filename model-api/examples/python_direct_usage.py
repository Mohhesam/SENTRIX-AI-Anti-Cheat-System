"""Use the model without the API. Run it from the model-api folder:

    PYTHONPATH=. python examples/python_direct_usage.py
"""

from pathlib import Path
from anti_cheat_predictor import AntiCheatPredictor

MODEL_PATH = Path("model/anti_cheat_model_bundle.joblib")
CSV_PATH = Path("../sample-data/telemetry.csv")

predictor = AntiCheatPredictor(MODEL_PATH)
result = predictor.predict_csv(CSV_PATH)

print(result["session_label"])
print(result["risk_level"])
print(result["cheat_window_ratio"])
