To build this project you need to have user secrets defined for the connection string

Run the following commands and replace the % with the correct value before building:
```Shell
dotnet user-secrets set "ResearchConference:Username" "%"
dotnet user-secrets set "ResearchConference:Password" "%"
dotnet user-secrets set "ResearchConference:Host" "%"
dotnet user-secrets set "ResearchConference:Port" %
dotnet user-secrets set "ResearchConference:Database" "%"
```
(Port does not need quotes because it is always an integer)
