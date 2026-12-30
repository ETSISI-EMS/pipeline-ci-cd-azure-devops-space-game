# Laboratorio de CI/CD con Azure DevOps: Space Game

Material de laboratorio de la ETSISI (UPM). El alumno automatiza la compilación, las pruebas y el despliegue en Azure App Service de una aplicación ASP.NET Core, usando GitHub y Azure Pipelines.

## Contenido

| Ruta | Descripción |
|---|---|
| `Tailspin.SpaceGame.Web/` | Aplicación web (.NET 10) |
| `Tailspin.SpaceGame.Web.Tests/` | Pruebas unitarias y de integración (xUnit) |
| `package.json`, `gulpfile.js` | Compilación de Sass y minificación (Node.js 22 o posterior) |
| `azuredeploy.json` | Plantilla ARM: App Service en el plan gratuito F1 |
| `azure-pipelines.yml` | Pipeline de CI/CD en YAML |
| `docs/guia/` | Fuente de la guía del laboratorio |

## Ejecutar en local

Requisitos: [SDK de .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0) y [Node.js 24](https://nodejs.org/).

```bash
npm ci
npm run build
dotnet test
dotnet run --project Tailspin.SpaceGame.Web
```

## Generar la guía

`docs/guia/guia.md` es la única fuente. `docs/guia/cursos.json` contiene los datos que cambian entre asignaturas: título, curso y dirección del repositorio.

```bash
python docs/guia/generar.py        # todas las asignaturas
python docs/guia/generar.py ems    # solo una
```

Crea los ficheros Word y PDF en `docs/salida/`. Necesita [pandoc](https://pandoc.org/) y, para el PDF, Microsoft Word en Windows.

## Origen y licencias

Este repositorio deriva de *mslearn-tailspin-spacegame-web*, creado por Microsoft para Microsoft Learn, con modificaciones de la ETSISI. No está mantenido ni respaldado por Microsoft.

- Documentación y otros contenidos de Microsoft: [Creative Commons Attribution 4.0](LICENSE).
- Código: [MIT](LICENSE-CODE).

Microsoft, Azure y otros productos citados pueden ser marcas de Microsoft. Las licencias no conceden derechos sobre sus nombres, logotipos o marcas.
