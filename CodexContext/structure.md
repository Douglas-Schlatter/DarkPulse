flowchart TD

&#x20;   classDef comp fill:#FFE86D,stroke:#A28E26,color:#574900

&#x20;   classDef event fill:#B8ACFB,stroke:#8A7BE0,color:#231266

&#x20;   classDef data fill:#DDDDD8,stroke:#8A8A7E,color:#434339



&#x20;   SM\["Simulation Manager"]:::comp

&#x20;   TM\["Telemetry Manager"]:::comp

&#x20;   GI1\["Game Instance"]:::comp

&#x20;   GI2\["Game Instance"]:::comp

&#x20;   GI3\["Game Instance"]:::comp

&#x20;   GI4\["Game Instance"]:::comp

&#x20;   GIN\["More instances"]:::data

&#x20;   GIL\["GameInstanceLogger<br/>GetLogableClasses() at start<br/>Logs to Asset/Logs/date-Time.csv every x ms<br/>Saves CSV on EndSimulation"]:::comp

&#x20;   IL\["Interface ILoggable<br/>GetLoggableVariables()"]:::data

&#x20;   GM\["Game Manager : ILoggable"]:::comp

&#x20;   EA(\["Event Activate"]):::event

&#x20;   EC(\["Event Communication"]):::event

&#x20;   MAP(("Map")):::comp

&#x20;   MB(("Map Bounderies")):::comp

&#x20;   NM(("NavMesh")):::comp

&#x20;   PB(("Player Bot")):::comp

&#x20;   BC\["BotController : ILoggable"]:::comp

&#x20;   SOH\["SO.BotHighSkill"]:::data

&#x20;   SOM\["SO.BotMediumSkill"]:::data

&#x20;   SOL\["SO.BotLowSkill"]:::data



&#x20;   subgraph AIZone\["AI Director"]

&#x20;       AID\["AID : ILoggable<br/>- Heuristicas"]:::comp

&#x20;       ML\["ML Agent"]:::data

&#x20;       BH\["Behaviour"]:::data

&#x20;       PY\["Python"]:::data

&#x20;   end



&#x20;   CMD(\["Comanda Inimigos / Loot"]):::event

&#x20;   AL\["AIDListener : ILoggable<br/>GetVariables() returns skill and challenge vectors<br/>receiveAlterations() applies alterations<br/>Inc/Dec TargetDifficulty, WaveInterval, EnemyHealth"]:::comp

&#x20;   ALT\["Alterations Array<br/>(deltaTargetDificulty, deltaWaveInterval, deltaEnemyHealth)<br/>Example: 1, 0, -1 will increase target dificulty by one, dont change wave interval, and decrease Enemyhealth by one"]:::data

&#x20;   SPM\["Spawn Manager : ILoggable"]:::comp

&#x20;   INST(\["Instancia"]):::event

&#x20;   EN(("Inimigos")):::comp

&#x20;   LO(("Loot")):::comp

&#x20;   ECT\["EnemyController"]:::comp



&#x20;   SM --> TM

&#x20;   SM --> GI1

&#x20;   SM --> GI2

&#x20;   SM --> GI3

&#x20;   SM --> GI4

&#x20;   SM -.-> GIN

&#x20;   GIL --> GI1

&#x20;   IL -.->|implemented by loggable classes| GIL

&#x20;   GI1 --> GM

&#x20;   GM --> EA

&#x20;   EA --> AID

&#x20;   EC --> GM

&#x20;   EC --> PB

&#x20;   GM --> MAP

&#x20;   MAP --> MB

&#x20;   MAP --> NM

&#x20;   PB --> BC

&#x20;   SOH --> BC

&#x20;   SOM --> BC

&#x20;   SOL --> BC

&#x20;   PY --> BH

&#x20;   BH --> ML

&#x20;   ML --> AID

&#x20;   AID --> CMD

&#x20;   CMD --> AL

&#x20;   ALT -.-> AL

&#x20;   AL --> SPM

&#x20;   SPM --> INST

&#x20;   INST --> EN

&#x20;   INST --> LO

&#x20;   EN --> ECT

