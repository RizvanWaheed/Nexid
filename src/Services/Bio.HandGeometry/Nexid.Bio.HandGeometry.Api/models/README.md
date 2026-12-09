# HandGeometry models

Place the licensed ONNX model(s) referenced under `Nexid:Biometrics:Engine` in `appsettings.json` here, or mount
them at `/app/models` in the container. Without them the service starts, reports `available: false` from
`GET /api/biometrics/hand-geometry/capabilities`, and returns `503 modality.unavailable` for captures.
