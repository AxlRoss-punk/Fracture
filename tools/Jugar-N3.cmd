@echo off
rem Arranca la build D067c directamente en N3 (1 jugador) con una clave de prueba nueva en cada ejecucion.
rem Uso: doble clic, o "Jugar-N3.cmd N2" para empezar en N2.
set NIVEL=%1
if "%NIVEL%"=="" set NIVEL=N3
set CLAVE=fracture.qa.campaign.%NIVEL%_%RANDOM%%RANDOM%%RANDOM%
start "" "%~dp0..\Builds\Fracture_D067c_28c3e14\Fracture.exe" -fracture-qa-profile D058 -fracture-qa-offline -fracture-qa-seed-level %NIVEL% -fracture-qa-campaign continue prueba -fracture-qa-progress-key %CLAVE%
