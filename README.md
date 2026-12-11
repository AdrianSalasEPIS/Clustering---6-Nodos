# Clúster de alta disponibilidad de seis nodos con Windows Server 2022

Proyecto del curso **Sistemas Operativos I**, Universidad Privada de Tacna, Escuela Profesional de Ingeniería de Sistemas (III Unidad, 2026).
Docente: Ing. Renzo Taco Coayla.

**Sitio del proyecto:** https://adriansalasepis.github.io/Clustering---6-Nodos/

## Descripción

Clúster de conmutación por error (Windows Server Failover Clustering) de seis nodos para una municipalidad distrital de Tacna. Cada nodo aloja un servicio (archivos, trámite documentario, base de datos, intranet, DHCP e impresión) y otro lo reemplaza si falla. Se construyó con once máquinas virtuales de Hyper-V en un servidor de Azure.

La municipalidad es un caso de estudio: su nombre se reserva y todos los usuarios y expedientes son ficticios.

## Resultados

- 14 de 14 pruebas cumplidas.
- En 18 cortes de energía, el corte más largo de un servicio fue de 100,1 s (meta: 120 s).
- Los traslados planificados interrumpieron cada servicio 25,7 s como máximo.
- El sistema de trámite respondió en 215 ms o menos con 50 usuarios simulados.
- No se demostró la disponibilidad de 99,5 %, que exige medir durante un mes.

## Contenido

| Carpeta | Contenido |
|---|---|
| [descargas](descargas) | Informe final, artículo IMRD, manuales y presentaciones en Word, PowerPoint y PDF |
| [evidencias](evidencias) | Registros de las pruebas, mediciones, capturas e incidentes |
| [guiones](guiones) | Guiones de PowerShell del montaje y de las pruebas |
| [codigo](codigo) | Sistema de trámite (ASP.NET Core y SQL Server) e intranet |
| [fuentes](fuentes) | 85 documentos en PDF usados como sustento |
| [prototipo](prototipo) | Guía de red para Packet Tracer (II Unidad) |

Los guiones no contienen contraseñas: las leen de un archivo local que cada instalación debe crear. Los derechos de los documentos de la carpeta `fuentes` pertenecen a sus autores y editoriales.

## Integrantes

| Integrante | Código |
|---|---|
| Salas Acuña, Adrian Fabricio | 2021069829 |
| Hualpa Flores, Cesar Fernando | 2024079783 |
| Jiménez Romero, Josué Andre | 2022074259 |
| Lazaro Cruz, Michael Enrique | 2024016776 |
| Carretero Hualpa, Victor Cesar | 2023078687 |
| Meneses Inquilla, Edison | 2022075741 |
