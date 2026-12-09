```mermaid
classDiagram
  direction TB

  classDef uml fill:#FFFFFF,stroke:#30343B,stroke-width:1.5px,color:#111111
  classDef data fill:#E8E0FF,stroke:#8D79C9,stroke-width:1.5px,color:#22154B
  classDef ai fill:#FFFFFF,stroke:#34B978,stroke-width:3px,color:#111111
  classDef python fill:#FFFFFF,stroke:#4A86E8,stroke-width:3px,color:#111111

  class SM["SimulationManager: ILogable, MonoBehaviour"]:::uml
  class GI["GameInstance: ILogable, MonoBehaviour"]:::uml
  class GIL["GameInstanceLogger: MonoBehaviour"]:::uml
  class GM["GameManager: ILogable, MonoBehaviour"]:::uml

  class BC["PlayerBotController: ILogable, PlayerController"]:::uml
  class BD["PlayerBotData: PlayerData"]:::data

  class MAP["MapGenerator: MonoBehaviour"]:::uml
  class AL["AIDListener: MonoBehaviour"]:::uml
  class SPM["SpawnManager: ILogable, MonoBehaviour"]:::uml
  class EN["EnemyController: MonoBehaviour"]:::uml

  namespace ArtificialIntelligenceDirector["Artificial Intelligence Director"] {
    class AID["AIDirectorAgent: Agent"]:::ai
    namespace PythonContext["Python Context"] {
      class PY["RunMLAgents.py"]:::python
    }
  }

  SM "1:1" --> GI
  GIL "1:1" --> GI
  GI "1:1" --> GM
  GM "1:1" --> BC
  GM "1:1" --> MAP
  GM "1:1" --> AID
  BC "0..1" --> BD
  AID "<br/>1:1" <--> AL : Observation Vector / Action Vector
  AID "1:1" <--> PY : ML-Agents API
  AL "1:1" --> SPM
  SPM "0..*" -->EN
```
