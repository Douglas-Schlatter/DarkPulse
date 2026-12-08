```mermaid
flowchart TD

  classDef comp fill:#FFE86D,stroke:#A28E26,color:#574900

  classDef event fill:#B8ACFB,stroke:#8A7BE0,color:#231266

  classDef data fill:#DDDDD8,stroke:#8A8A7E,color:#434339



  SM["Simulation Manager"]:::comp

  TM["Telemetry Manager"]:::comp

  GI1["Game Instance"]:::comp

  GI2["Game Instance"]:::comp

  GI3["Game Instance"]:::comp

  GI4["Game Instance"]:::comp

  GIN["More instances"]:::data

  GIL["GameInstanceLogger<br/>GetLogableClasses() at start<br/>Logs to Asset/Logs/date-Time.csv every x ms<br/>Saves CSV on EndSimulation"]:::comp

  IL["Interface ILoggable<br/>GetLoggableVariables()"]:::data

  GM["Game Manager : ILoggable"]:::comp

  EA(["Event Activate"]):::event

  EC(["Event Communication"]):::event

  MAP(("Map")):::comp

  MB(("Map Bounderies")):::comp

  NM(("NavMesh")):::comp

  PB(("Player Bot")):::comp

  BC["BotController : ILoggable"]:::comp

  SOH["SO.BotHighSkill"]:::data

  SOM["SO.BotMediumSkill"]:::data

  SOL["SO.BotLowSkill"]:::data



  subgraph AIZone["AI Director"]

      AID["AID : ILoggable<br/>- Heuristicas"]:::comp

      ML["ML Agent"]:::data

      BH["Behaviour"]:::data

      PY["Python"]:::data

  end



  CMD(["Comanda Inimigos / Loot"]):::event

  AL["AIDListener : ILoggable<br/>GetVariables() returns skill and challenge vectors<br/>receiveAlterations() applies alterations<br/>Inc/Dec TargetDifficulty, WaveInterval, EnemyHealth"]:::comp

  ALT["Alterations Array<br/>(deltaTargetDificulty, deltaWaveInterval, deltaEnemyHealth)<br/>Example: 1, 0, -1 will increase target dificulty by one, dont change wave interval, and decrease Enemyhealth by one"]:::data

  SPM["Spawn Manager : ILoggable"]:::comp

  INST(["Instancia"]):::event

  EN(("Inimigos")):::comp

  LO(("Loot")):::comp

  ECT["EnemyController"]:::comp



  SM --> TM

  SM --> GI1

  SM --> GI2

  SM --> GI3

  SM --> GI4

  SM -.-> GIN

  GIL --> GI1

  IL -.->|implemented by loggable classes| GIL

  GI1 --> GM

  GM --> EA

  EA --> AID

  EC --> GM

  EC --> PB

  GM --> MAP

  MAP --> MB

  MAP --> NM

  PB --> BC

  SOH --> BC

  SOM --> BC

  SOL --> BC

  PY --> BH

  BH --> ML

  ML --> AID

  AID --> CMD

  CMD --> AL

  ALT -.-> AL

  AL --> SPM

  SPM --> INST

  INST --> EN

  INST --> LO

  EN --> ECT
```
