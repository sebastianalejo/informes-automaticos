const formularioInforme = document.querySelector("[data-informe-form]");
const empresasInforme = formularioInforme.elements.EmpresaId;
const gruposInforme = formularioInforme.elements.GrupoId;
const estadoGrupos = document.getElementById("grupos-estado");
const guardarInforme = formularioInforme.querySelector("button[type='submit']");
let solicitudGrupos;

empresasInforme.addEventListener("change", async () => {
    solicitudGrupos?.abort();
    gruposInforme.options.length = 1;
    gruposInforme.selectedIndex = 0;
    gruposInforme.disabled = true;
    guardarInforme.disabled = true;

    if (!empresasInforme.value) {
        estadoGrupos.textContent = "Selecciona una empresa para ver sus grupos.";
        return;
    }

    const solicitud = new AbortController();
    solicitudGrupos = solicitud;
    const url = new URL(formularioInforme.dataset.gruposUrl, document.baseURI);
    url.searchParams.set("empresaId", empresasInforme.value);
    estadoGrupos.textContent = "Cargando grupos…";

    try {
        const respuesta = await fetch(url, { signal: solicitud.signal });
        if (!respuesta.ok) {
            throw new Error("La consulta de grupos falló.");
        }

        const grupos = await respuesta.json();
        if (solicitud.signal.aborted) {
            return;
        }

        for (const grupo of grupos) {
            gruposInforme.add(new Option(grupo.nombre, grupo.id));
        }

        gruposInforme.disabled = grupos.length === 0;
        guardarInforme.disabled = gruposInforme.disabled || formularioInforme.elements.PlantillaId.options.length < 2;
        estadoGrupos.textContent = gruposInforme.disabled ? "Esta empresa aún no tiene grupos de contacto." : "";
    } catch {
        if (!solicitud.signal.aborted) {
            estadoGrupos.textContent = "No se pudieron cargar los grupos. Vuelve a seleccionar la empresa.";
        }
    }
});
