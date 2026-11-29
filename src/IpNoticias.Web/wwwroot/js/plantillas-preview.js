(() => {
	const demo = {
		informe: 'Informe mensual de menciones',
		empresa: 'Grupo Andino S.A.',
		periodicidad: 'Mensual',
		periodo: '01/02/2026 - 28/02/2026',
		generado: 'Generado el 28/02/2026 a las 18:30',
		resumen: {
			total_menciones: 128,
			alcance_total: '1.2 M',
			positivas: 64,
			negativas: 22,
			porcentaje_positivas: 50,
			porcentaje_neutras: 33,
			porcentaje_negativas: 17,
			fuentes: [
				{ nombre: 'Portal web', total: 48, porcentaje: 38 },
				{ nombre: 'X (Twitter)', total: 42, porcentaje: 33 },
				{ nombre: 'Facebook', total: 25, porcentaje: 20 },
				{ nombre: 'Prensa digital', total: 13, porcentaje: 10 }
			],
			topicos: [
				{ nombre: 'Servicio', total: 38 },
				{ nombre: 'Marca', total: 31 },
				{ nombre: 'Campaña', total: 24 },
				{ nombre: 'Producto', total: 18 }
			],
			top_menciones: [
				{ fuente: 'Portal web', autor: 'El Comercio', fecha_texto: '26/02/2026', texto: 'La nueva campaña de Grupo Andino destaca por su alcance y respuesta positiva.', sentimiento: 'Positivo', topico: 'Campaña', alcance_texto: '185 mil' },
				{ fuente: 'X (Twitter)', autor: '@cliente_verificado', fecha_texto: '22/02/2026', texto: 'Usuarios valoran la rapidez de atención durante el periodo.', sentimiento: 'Positivo', topico: 'Servicio', alcance_texto: '96 mil' },
				{ fuente: 'Facebook', autor: '@comunidad_local', fecha_texto: '17/02/2026', texto: 'Se registran consultas sobre la disponibilidad del producto.', sentimiento: 'Neutro', topico: 'Producto', alcance_texto: '41 mil' }
			]
		}
	};

	const getValue = (path, scope) => {
		const parts = path.trim().split('.');
		let value = scope;
		for (const part of parts) {
			if (value === undefined || value === null) return '';
			if (part === 'size' && Array.isArray(value)) {
				value = value.length;
				continue;
			}
			value = value[part];
		}
		return value ?? '';
	};

	const htmlEscape = value => String(value)
		.replaceAll('&', '&amp;').replaceAll('<', '&lt;').replaceAll('>', '&gt;')
		.replaceAll('"', '&quot;').replaceAll("'", '&#39;');

	const conditionIsTrue = expression => {
		const match = expression.trim().match(/^([\w.]+)\s*(==|!=)\s*(.+)$/);
		if (!match) return Boolean(getValue(expression, demo));
		let value = getValue(match[1], demo);
		const expected = match[3].trim().replace(/^['"]|['"]$/g, '');
		if (expected === '0') value = Number(value);
		return match[2] === '==' ? String(value) === expected : String(value) !== expected;
	};

	const renderDemo = source => {
		let rendered = source;
		rendered = rendered.replace(/\{\{\s*for\s+(\w+)\s+in\s+([\w.]+)\s*\}\}([\s\S]*?)\{\{\s*end\s*\}\}/g,
			(_, itemName, collectionPath, body) => (getValue(collectionPath, demo) || []).map(item => {
				const scope = { ...demo, [itemName]: item };
				return body.replace(/\{\{\s*([^{}|]+?)(?:\s*\|\s*([^{}]+?))?\s*\}\}/g,
					(_, path, filter) => filter?.trim() === 'html.escape' ? htmlEscape(getValue(path, scope)) : getValue(path, scope));
			}).join(''));

		let previous;
		do {
			previous = rendered;
			rendered = rendered.replace(/\{\{\s*if\s+([^}]+)\s*\}\}([\s\S]*?)(?:\{\{\s*else\s*\}\}([\s\S]*?))?\{\{\s*end\s*\}\}/g,
				(_, expression, whenTrue, whenFalse = '') => conditionIsTrue(expression) ? whenTrue : whenFalse);
		} while (rendered !== previous);

		return rendered.replace(/\{\{\s*([^{}|]+?)(?:\s*\|\s*([^{}]+?))?\s*\}\}/g,
			(_, path, filter) => filter?.trim() === 'html.escape' ? htmlEscape(getValue(path, demo)) : getValue(path, demo));
	};

	window.inicializarVistaPreviaPlantilla = editor => {
		const frame = document.getElementById('htmlPreview');
		if (!frame) return;
		const update = () => { frame.srcdoc = renderDemo(editor.value); };
		editor.addEventListener('input', update);
		update();
	};
})();
