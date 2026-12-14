## SEP 3 group 4
### VICTOR, BATOR, MARTIN
# TRASH TO TREASURE


# Graph test

```mermaid
flowchart 
    A[I am testing] --> B[how this diagramming works]
    B --> C[i dont know what im doing]
    E[saw it in another repo] --> D
    C --> D[i have no idea]
    F[looked cool] --> D
    D --> G[chat check it out help]
```

```mermaid
architecture-beta 

group api(internet)[Trash To Treasure]
group api1(internet)[Client] in api
group api2(server)[Logic Server] in api
group api3(server)[Data Server] in api

service internet(internet)[Testing Tools] in api1
service app(internet)[Web Application] in api1

service code(disk)[C Sharp Web Aplication] in api2

service data(server)[Data Server] in api3
service database(server)[Neon Database] in api3

app:B-->T:code
code:B-->T:data
internet:B--T:code
data:R-->L:database

```
