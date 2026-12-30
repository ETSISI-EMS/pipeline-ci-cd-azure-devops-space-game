![](img/devops.png){width=11cm}

Este laboratorio introduce al alumno en el uso de GitHub, Azure DevOps y Azure. El alumno aprenderá a desplegar una aplicación ASP.NET Core en Azure App Service mediante un pipeline de CI/CD definido en Azure DevOps, a partir del código disponible en un repositorio de GitHub.

# Introducción

Una empresa de desarrollo software contrata a los alumnos de la ETSISI para gestionar y automatizar el ciclo de vida de sus aplicaciones (ALM). La empresa desarrolla aplicaciones ASP.NET y necesita un ingeniero con conocimientos en integración continua (*continuous integration*), entrega continua (*continuous delivery*) y despliegue continuo (*continuous deployment*) que automatice el pipeline de despliegue. A día de hoy, sus aplicaciones se despliegan en servidores *on-premise* de la propia empresa.

La empresa ha firmado un contrato con Microsoft Azure para migrar sus aplicaciones a la nube, con el objetivo de reducir los costes de mantenimiento de sus servidores y mejorar la escalabilidad, sobre todo en momentos de uso intensivo.

Como proyecto piloto, la empresa pide a los alumnos que automaticen el pipeline de despliegue de la aplicación web de uno de sus videojuegos, Space Game^[Space Game es un ejemplo didáctico creado por Microsoft para sus cursos de Azure DevOps.], que implementa el patrón Modelo-Vista-Controlador (MVC).

![Patrón Modelo-Vista-Controlador](img/mvc.png){width=10cm}

No se requieren conocimientos previos de este lenguaje ni de estas tecnologías. Las tareas de este trabajo no son las de un programador, sino las de un ingeniero especializado en CI/CD y automatización (*Build & Release Engineer* o *DevOps Engineer*). El pipeline que se va a implementar es el siguiente:

![Pipeline de CI/CD ([adaptada de Mind the Product](https://www.mindtheproduct.com/what-the-hell-are-ci-cd-and-devops-a-cheatsheet-for-the-rest-of-us/))](img/pipeline.png){width=12cm}

## Tecnologías utilizadas

| Elemento | Versión o servicio |
|:-----------------------------|:---------------------------------------------|
| Aplicación | ASP.NET Core sobre .NET 10 (LTS) |
| Estilos y JavaScript | Sass y gulp, sobre Node.js 24 |
| Pruebas | xUnit |
| Agente de CI/CD | Agente de Microsoft `windows-2025` |
| Infraestructura | Plantilla ARM, Azure App Service (plan gratuito F1) |

# Pasos previos

Estos pasos pueden requerir tiempo de espera o la ayuda del profesorado. **Hazlos con antelación.** Utiliza siempre la cuenta de la UPM.

## Tarea 1. Suscripción de Azure

Obtén el crédito para Microsoft Azure según las instrucciones del profesorado. Después entra en <https://portal.azure.com> y comprueba en **Suscripciones** que tu suscripción aparece activa.

**Sobre el coste.** La plantilla del laboratorio crea un plan de App Service **F1, que es gratuito**. Aun así, el uso del crédito es responsabilidad del estudiante: al terminar, borra los recursos como se indica en la sección 8.

## Tarea 2. Organización de Azure DevOps

Una organización agrupa proyectos.

1. Entra en <https://aex.dev.azure.com> con la cuenta de la UPM.
2. Crea una organización, por ejemplo `{{SIGLAS}}-NombreAlumno`.

A partir de ahora, tus proyectos estarán en `https://dev.azure.com/NOMBRE-DE-TU-ORGANIZACION`.

## Tarea 3. Permitir la ejecución de pipelines

Los pipelines se ejecutan en máquinas de Microsoft (*Microsoft-hosted agents*). Las organizaciones nuevas no las tienen activadas. Para recibir el [cupo gratuito](https://learn.microsoft.com/en-us/azure/devops/pipelines/licensing/concurrent-jobs?view=azure-devops) (un trabajo simultáneo y 1.800 minutos al mes en proyectos privados), hay que vincular la organización a una suscripción de Azure:

1. En la organización, entra en **Organization settings > Billing**.
2. Pulsa **Set up billing**, elige tu suscripción y guarda.
3. En **Organization settings > Parallel jobs**, comprueba que en *Private projects* hay un trabajo *Microsoft-hosted* disponible.

La suscripción y la organización deben pertenecer al mismo directorio de Microsoft Entra (el de la UPM). Las suscripciones de prueba gratuita (*Free Trial*) [no son válidas](https://learn.microsoft.com/en-us/azure/devops/organizations/billing/set-up-billing-for-your-organization-vs?view=azure-devops) para este paso.

Si falta este paso, los pipelines fallarán con este error:

```
##[error]No hosted parallelism has been purchased or granted.
```

## Tarea 4. Habilitar el editor clásico

La tendencia actual es describir los pipelines como código (YAML). En este laboratorio se usa primero el editor gráfico, llamado *clásico*, por motivos didácticos; en la sección 7 se verá el equivalente en YAML.

En las organizaciones nuevas, el editor clásico puede estar deshabilitado. En **Organization settings > Pipelines > Settings**, deja en **Off** estas dos opciones:

- *Disable creation of classic build pipelines*
- *Disable creation of classic release pipelines*

![Las dos últimas opciones deben quedar en Off](img/ajustes-clasico.png){width=14cm}

Si no puedes cambiarlas, revisa que seas el propietario de la organización.

**Comprobación.** Tienes una suscripción activa, una organización con un trabajo *Microsoft-hosted* y el editor clásico habilitado.

# Control de versiones

La empresa utiliza Git como sistema de control de versiones y GitHub como plataforma de alojamiento y colaboración. El repositorio del laboratorio es:

<{{REPO_URL}}>

Cada alumno necesita su propia copia:

1. Inicia sesión en GitHub y abre el repositorio.
2. Pulsa **Use this template > Create a new repository**.
3. Elige tu cuenta como propietaria, ponle un nombre y créalo.

Echa un vistazo al código para tener una idea general:

| Ruta | Contenido |
|:-----------------------------------|:--------------------------------------------|
| `Tailspin.SpaceGame.Web/` | Aplicación web ASP.NET Core |
| `Tailspin.SpaceGame.Web.Tests/` | Pruebas unitarias y de integración |
| `package.json`, `gulpfile.js` | Herramientas para generar CSS y JavaScript |
| `azuredeploy.json` | Infraestructura como código |
| `azure-pipelines.yml` | Pipeline en YAML (sección 7) |

**Comprobación.** El repositorio aparece en tu cuenta y su rama principal es `main`.

# Proyecto y conexión con Azure

## Tarea 1. Crear el proyecto

En tu organización, pulsa **New project**. Ponle un nombre (por ejemplo, `SpaceGame`), elige visibilidad **Private** y créalo.

## Tarea 2. Crear la conexión con Azure

Azure DevOps necesita permiso para crear recursos en tu suscripción. Ese permiso se guarda en una *service connection*. Usaremos una conexión con identidad federada, que evita guardar contraseñas en Azure DevOps.

1. En el proyecto, entra en **Project settings > Service connections** y pulsa **New service connection**.
2. Elige **Azure Resource Manager** y pulsa **Next**.
3. Configura la conexión con estos valores:

| Campo | Valor |
|:-----------------------------|:---------------------------------------------|
| Identity type | App registration (automatic) |
| Credential | Workload identity federation |
| Scope level | Subscription |
| Subscription | La tuya |
| Resource group | Vacío (lo creará el pipeline) |
| Service connection name | `azure-spacegame` |
| Grant access permission to all pipelines | Sin marcar |

Para crearla necesitas el rol **Owner** en la suscripción. Si aparece un error de permisos, consulta la sección 9.

**Comprobación.** `azure-spacegame` aparece en la lista de conexiones.

# Pipeline de CI (Build)

La figura muestra los pasos. El paso 1 configura el repositorio de código fuente. El paso 2 compila la aplicación en el servidor de integración continua. El paso 3 ejecuta las pruebas.

![Pasos del pipeline de CI](img/pipeline-ci.png){width=12cm}

## Paso 1. Conectar el repositorio

1. En el menú **Pipelines > Pipelines**, pulsa **Create Pipeline**.
2. En la parte inferior de la pantalla *Where is your code?*, elige **Use the classic editor**.

![Enlace al editor clásico, en la parte inferior](img/editor-clasico.png){width=12cm}

3. Selecciona **GitHub**, autoriza la conexión y elige el repositorio que creaste en la sección 3 y la rama `main`.

![Autorización de GitHub](img/autorizar-github.png){width=14cm}

**Importante.** Autoriza la conexión con la cuenta de GitHub propietaria del repositorio. Si tienes varias cuentas, comprueba antes con cuál has iniciado sesión en el navegador. Con una cuenta que no administre el repositorio, la integración continua no funcionará.

## Paso 2. Elegir la plantilla

Elige la plantilla **ASP.NET Core** (no confundir con *ASP.NET Core (.NET Framework)*) y pulsa **Apply**. Si no aparece, utiliza el buscador.

![Plantilla ASP.NET Core](img/plantilla-aspnet.png){width=12cm}

El pipeline ya incluye las tareas *Restore*, *Build*, *Test*, *Publish* y *Publish Artifact*. Pulsa sobre **Pipeline**, en la parte superior, y revisa sus propiedades:

| Campo | Valor |
|:-----------------------------|:---------------------------------------------|
| Agent pool | Azure Pipelines |
| Agent Specification | `windows-2025` |
| Project(s) to restore and build | `**/*.csproj` |
| Project(s) to test | `**/*[Tt]ests/*.csproj` |

Un [agente](https://learn.microsoft.com/en-us/azure/devops/pipelines/agents/agents?view=azure-devops) es el software que ejecuta las tareas. Fijamos `windows-2025` en lugar de `windows-latest` para que el laboratorio no cambie cuando Microsoft actualice esa etiqueta.

## Paso 3. Añadir las tareas de Node.js

La empresa usa Node.js como tecnología complementaria: Sass genera las hojas de estilo y gulp reduce el tamaño de los ficheros CSS y JavaScript. Estas tareas deben ejecutarse **antes de Restore**.

Pulsa **+** en *Agent job 1*, busca cada tarea, añádela y arrástrala a su posición.

**Tarea A: Node.js tool installer** (versión `0.*`). Instala la versión de Node.js indicada. Para encontrarla, busca `Node.js` y despliega **Deprecated tasks**, al final de la lista. Está marcada como obsoleta porque su sustituta, `UseNode@1`, no aparece en el editor clásico; la usaremos en la versión YAML (sección 7).

| Campo | Valor |
|:-----------------------------|:---------------------------------------------|
| Version Spec | `24.x` |

No elijas *Node.js tasks runner installer*, aunque aparezca la primera: no instala el Node.js que necesita la aplicación, sino versiones antiguas (6, 10 o 16) para uso interno del agente. Tampoco hace falta ninguna extensión del *Marketplace*.

**Tarea B: npm** (versión `1.*`). Instala los paquetes que indican `package.json` y `package-lock.json`. npm es un gestor de paquetes para Node.js, similar a Maven para Java. El comando `ci` instala exactamente las versiones registradas, de modo que todos los alumnos obtienen el mismo resultado.

| Campo | Valor |
|:-----------------------------|:---------------------------------------------|
| Command | `ci` |
| Working folder | Vacío |

**Tarea C: Command line** (versión `2.*`). Convierte los ficheros Sass (`.scss`) en CSS.

| Campo | Valor |
|:-----------------------------|:---------------------------------------------|
| Display name | `Compilar Sass` |
| Script | `npm run sass` |

**Tarea D: gulp** (versión `1.*`). Ejecuta los pasos definidos en `gulpfile.js`.

| Campo | Valor |
|:-----------------------------|:---------------------------------------------|
| gulp File Path | `gulpfile.js` |
| gulp Task(s) | Vacío |

**Tarea E: Command line** (versión `2.*`). Guarda en la web qué compilación la generó, para que el equipo de calidad sepa qué versión está probando.

| Campo | Valor |
|:-----------------------------|:---------------------------------------------|
| Display name | `Información de compilación` |
| Script | `echo $(Build.DefinitionName), $(Build.BuildId), $(Build.BuildNumber) > buildinfo.txt` |
| Advanced > Working Directory | `Tailspin.SpaceGame.Web/wwwroot` |

## Paso 4. Incluir la infraestructura en el artefacto

La empresa ha desarrollado una plantilla, `azuredeploy.json`, que crea los recursos de Azure que necesita la aplicación. Esta práctica se conoce como *Infrastructure as Code*. Para que el pipeline de CD pueda usarla, hay que copiarla al artefacto que genera el pipeline de CI.

**Tarea F: Copy files** (versión `2.*`). Colócala **antes de Publish Artifact**.

| Campo | Valor |
|:-----------------------------|:---------------------------------------------|
| Source Folder | Vacío |
| Contents | `azuredeploy.json` |
| Target Folder | `$(Build.ArtifactStagingDirectory)` |

## Paso 5. Revisar el orden y ejecutar

El orden final debe ser este:

| N.º | Tarea | Función |
|:----|:---------------------------|:-------------------------------------------|
| 1 | Node.js tool installer | Instala Node.js 24 |
| 2 | npm | Instala los paquetes de Node.js |
| 3 | Compilar Sass | Genera los ficheros CSS |
| 4 | gulp | Minimiza CSS y JavaScript |
| 5 | Información de compilación | Crea `buildinfo.txt` |
| 6 | Restore | Instala las dependencias de .NET |
| 7 | Build | Compila la aplicación y las pruebas |
| 8 | Test | Ejecuta las pruebas |
| 9 | Publish | Empaqueta la aplicación en un `.zip` |
| 10 | Copy files | Añade `azuredeploy.json` |
| 11 | Publish Artifact | Publica el artefacto `drop` |

Pulsa **Save & queue** y después **Save and run**.

![Guardar y ejecutar](img/guardar-encolar.png){width=12cm}

Abre el trabajo (*job*) e interpreta el log a medida que se ejecutan las tareas.

**Comprobación.** Al terminar:

- Todas las tareas aparecen en verde.
- La pestaña **Tests** muestra 10 pruebas superadas.
- En el resumen aparece un artefacto publicado, `drop`, con dos ficheros: `azuredeploy.json` y `Tailspin.SpaceGame.Web.zip`.

No continúes hasta que se cumplan los tres puntos.

# Pipeline de CD (Release)

Una vez realizados los pasos 1 a 3 (CI), el paso 4 despliega la aplicación en un entorno de producción o similar (*staging*, QA, preproducción).

![El paso 4 corresponde al despliegue](img/pipeline-cd.png){width=12cm}

## Paso 1. Crear la release

1. En el menú lateral, entra en **Pipelines > Releases** (no en *Pipelines > Pipelines*, que es donde creaste el pipeline de CI) y pulsa **New pipeline**. Si ya existe alguna release, usa **New > New release pipeline**.
2. Elige la plantilla **Azure App Service deployment** y pulsa **Apply**. App Service es una PaaS (*Platform as a Service*): permite desplegar aplicaciones web sin gestionar servidores, redes ni sistemas operativos.

![Plantilla de despliegue](img/plantilla-app-service.png){width=14cm}

Si en la lista aparecen *YAML* o *Azure Web App for ASP.NET*, estás creando otro pipeline de CI: sal sin guardar y entra en **Releases**.

3. Cambia el nombre de *Stage 1* por `Prod`.
4. Pulsa **Add an artifact**, elige el tipo **Build**, selecciona tu pipeline de CI en **Source** y pulsa **Add**.

## Paso 2. Definir las variables

En la pestaña **Variables**, añade:

| Name | Value |
|:-----------------------------|:---------------------------------------------|
| `WebsiteName` | `webspacegamewebapp` + tu número de matrícula |
| `HostingPlan` | `webspacegameplan` |

Por ejemplo, `webspacegamewebappw0140`. El nombre del sitio web **debe ser único en todo Azure**, porque forma parte de su dirección. Usa solo letras, números y guiones.

## Paso 3. Configurar el stage

En la pestaña **Tasks**, selecciona **Prod** y rellena:

| Campo | Valor |
|:-----------------------------|:---------------------------------------------|
| Azure subscription | `azure-spacegame` (en *Available Azure service connections*) |
| App type | Web App on Windows |
| App service name | `$(WebsiteName)` |

Escribe `$(WebsiteName)` a mano: la aplicación aún no existe y no aparecerá en el desplegable.

Después selecciona **Run on agent** y configura el agente:

| Campo | Valor |
|:-----------------------------|:---------------------------------------------|
| Agent pool | Azure Pipelines |
| Agent Specification | `windows-2025` |

## Paso 4. Crear la infraestructura

Hasta ahora solo se ha definido dónde se despliega la aplicación, pero los recursos no existen. Añade con **+** la tarea **ARM template deployment** y colócala **antes** de *Deploy Azure App Service*.

![Búsqueda de la tarea](img/buscar-arm.png){width=13cm}

| Campo | Valor |
|:-----------------------------|:---------------------------------------------|
| Task version | `3.*` |
| Deployment scope | Resource Group |
| Azure Resource Manager connection | `azure-spacegame` |
| Subscription | La tuya |
| Action | Create or update resource group |
| Resource group | `Space_Game_DevOps_RG` |
| Location | West Europe |
| Template location | Linked artifact |
| Template | Botón **...** y elegir `drop/azuredeploy.json` |
| Deployment mode | Incremental |

En **Override template parameters**, pulsa el botón **...** y asigna las variables. Deja `location` con su valor por defecto.

![Parámetros de la plantilla](img/parametros-plantilla.png){width=8cm}

El campo debe quedar así:

```
-webAppName "$(WebsiteName)" -hostingPlanName "$(HostingPlan)"
```

Si aparece también `-location`, elimínalo para que se use la región del grupo de recursos.

## Paso 5. Revisar la tarea de despliegue

Selecciona **Deploy Azure App Service** y comprueba:

| Campo | Valor |
|:-----------------------------|:---------------------------------------------|
| Task version | `5.*` |
| Connection type | Azure Resource Manager |
| App Service name | `$(WebsiteName)` |
| Package or folder | `$(System.DefaultWorkingDirectory)/**/*.zip` |

## Paso 6. Desplegar

1. Pulsa **Save** para guardar el pipeline.
2. Pulsa **Create release** y después **Create**.

![Crear una release](img/crear-release.png){width=11cm}

3. Pulsa **View releases** y sigue la ejecución. Si se solicita permiso para usar la conexión con Azure, concédelo.

**Comprobación.** Al terminar:

- El stage `Prod` aparece como *Succeeded*.
- En <https://portal.azure.com>, el grupo `Space_Game_DevOps_RG` contiene un *App Service plan* y un *App Service*.
- La web funciona en la dirección (*Default domain*) que muestra el App Service. La primera carga puede tardar.
- Si añades `/buildinfo.txt` a la dirección, aparece el número de la compilación desplegada.

![Space Game en producción](img/web-inicial.png){width=13cm}

## Paso 7. Automatizar la integración y el despliegue

DevOps promueve trabajar con cambios pequeños que se fusionen lo antes posible con la rama principal, al menos una vez al día e idealmente con cada commit. También promueve reducir las dependencias fuera del equipo, de modo que cada artefacto que supere las pruebas pueda desplegarse en producción.

**Integración continua.** Edita el pipeline de CI y, en la pestaña **Triggers**, marca **Enable continuous integration** para la rama `main`. Guarda sin encolar (**Save**). Si aparece el error *Unable to configure a service on the selected GitHub repository*, consulta la sección 9.

**Despliegue continuo.** Edita la release, pulsa el icono del rayo sobre el artefacto y activa **Continuous deployment trigger**. En *Build branch filters*, añade la rama `main`. Guarda.

**Prueba.** Realiza un cambio desde el editor de GitHub:

1. Abre `Tailspin.SpaceGame.Web/wwwroot/css/site.scss`. No edites `site.css` ni `site.min.css`: el pipeline los vuelve a generar.
2. En el bloque `.intro`, cambia `background-color` de `#666` a otro color, por ejemplo `#0a5`.
3. Haz commit en la rama `main`.

![Cambio en site.scss](img/cambio-scss.png){width=11cm}

**Comprobación.** Sin ninguna acción manual, el commit lanza una *build*; al completarse, se crea una *release*, y la web muestra el nuevo color. Si sigues viendo el anterior, recarga con Ctrl+F5. El número de `/buildinfo.txt` también habrá cambiado.

![La web tras el cambio](img/web-cambio.png){width=13cm}

# El mismo pipeline como código (YAML)

El fichero `azure-pipelines.yml` describe en un solo documento los pipelines de CI y CD que has creado:

| | Editor clásico | YAML |
|:-------------------|:-----------------------------|:-----------------------------|
| Dónde se guarda | En Azure DevOps | En el repositorio, junto al código |
| Historial y revisión | Pestaña *History* | Commits y *pull requests* |
| CI y CD | Dos pipelines | Dos *stages* de un pipeline |
| Reutilización | Exportar e importar | Copiar el fichero |

Para ejecutarlo:

1. Desactiva los dos disparadores del paso anterior, para que no se ejecuten a la vez ambas versiones.
2. En GitHub, edita `azure-pipelines.yml`: asigna a `websiteName` el mismo nombre que usaste en `WebsiteName` y haz commit en `main`.
3. En **Pipelines > New pipeline**, elige **GitHub** y tu repositorio. Si GitHub lo solicita, autoriza la aplicación *Azure Pipelines*.
4. Azure DevOps detectará el fichero. Si pide elegir una configuración, selecciona **Existing Azure Pipelines YAML file**.
5. Pulsa **Run**. La primera vez, el *stage* `CD` esperará a que concedas permiso para usar la conexión con Azure: pulsa **View** y **Permit**.

**Comprobación.** Los *stages* `CI` y `CD` terminan en verde y la web sigue funcionando.

**Para reflexionar.** Localiza en el fichero cada una de las 11 tareas de la sección 5. ¿Qué ventajas tiene que el pipeline esté bajo control de versiones?

# Limpieza de recursos

Cuando hayas terminado y tengas las capturas de la entrega:

1. En el portal de Azure, abre el grupo de recursos `Space_Game_DevOps_RG`.
2. Pulsa **Delete resource group**, escribe su nombre y confirma.
3. Desactiva los disparadores de los pipelines que sigan activos. De lo contrario, un nuevo commit volvería a crear los recursos.

**Comprobación.** El grupo ya no aparece en **Grupos de recursos**.

# Problemas frecuentes

**`No hosted parallelism has been purchased or granted`**

: La organización no tiene agentes disponibles. Revisa la tarea 3 de la sección 2.

**No aparece *Use the classic editor* o *Releases***

: El editor clásico está deshabilitado. Revisa la tarea 4 de la sección 2.

**`Unable to configure a service on the selected GitHub repository`**

: Azure DevOps no ha podido crear el *webhook* que le avisa de cada commit, así que la build no se lanzará sola. Suele ocurrir cuando la conexión se autorizó con una cuenta que no administra el repositorio. Inicia sesión en GitHub con la cuenta propietaria (una ventana de incógnito evita mezclar cuentas). En el pipeline de CI, entra en **Tasks > Get sources**, pulsa **Change**, crea una conexión nueva y vuelve a elegir el repositorio. Después, guarda de nuevo en **Triggers**. En GitHub, **Settings > Webhooks** debe mostrar el webhook.

**No aparece la plantilla *Azure App Service deployment***

: Estás en las plantillas de CI. Entra en **Pipelines > Releases** y crea desde allí el pipeline.

**No se puede crear la conexión con Azure**

: Necesitas el rol *Owner* en la suscripción y permiso para registrar aplicaciones en el directorio de la UPM. Si no los tienes, avisa al profesorado.

**`npm ci` falla**

: Comprueba que la tarea de Node.js es la primera, con la versión `24.x`, y que no has modificado `package.json` ni `package-lock.json`.

**No se encuentra gulp o `sass`**

: La tarea npm debe ejecutarse antes que Sass y gulp.

**`A compatible .NET SDK was not found`**

: El agente no tiene .NET 10. Comprueba que usa `windows-2025`. Si persiste, añade antes de *Restore* la tarea *Use .NET Core* con la opción *Use global json*.

**La release no encuentra `azuredeploy.json`**

: La tarea *Copy files* falta o está después de *Publish Artifact*. Corrígela, ejecuta de nuevo el pipeline de CI y crea otra release.

**El nombre del sitio web ya está en uso**

: Cambia `WebsiteName` por un nombre único.

**La región no está permitida o no hay cuota para el plan F1**

: Algunas suscripciones limitan las regiones. Borra el grupo de recursos si llegó a crearse y elige otra región en *Location*.

**La web responde *403 - This web app is stopped***

: El plan F1 tiene una cuota diaria de CPU. Espera a que se renueve.

**El cambio de color no aparece**

: Comprueba que editaste `site.scss`, que la release ha terminado y recarga con Ctrl+F5.

# Para saber más

- [Documentación de Azure DevOps](https://learn.microsoft.com/es-es/azure/devops/?view=azure-devops)
- [Azure Pipelines](https://learn.microsoft.com/es-es/azure/devops/pipelines/get-started/what-is-azure-pipelines?view=azure-devops)
- [Azure App Service](https://learn.microsoft.com/es-es/azure/app-service/overview)
- [Plantillas ARM](https://learn.microsoft.com/es-es/azure/azure-resource-manager/templates/overview)
