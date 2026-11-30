document.addEventListener("submit", function (event) {
	const form = event.target;
	if (!(form instanceof HTMLFormElement) || form.classList.contains("no-loading")) return;
	const button = form.querySelector("button[type='submit']");
	if (!button) return;
	button.disabled = true;
	const label = button.querySelector(".submit-label");
	const loading = button.querySelector(".loading-label");
	if (label && loading) { label.classList.add("d-none"); loading.classList.remove("d-none"); }
});

document.querySelectorAll("[data-live-search]").forEach(function (searchBox) {
	const input = searchBox.querySelector("[data-search-input]");
	const clearButton = searchBox.querySelector("[data-search-clear]");
	const table = document.querySelector(input.dataset.searchTarget);
	const emptyMessage = table.parentElement.querySelector("[data-search-empty]");
	const rows = Array.from(table.querySelectorAll("[data-search-row]"));

	const normalize = value => value.toLocaleLowerCase("es").normalize("NFD").replace(/[\u0300-\u036f]/g, "");

	const updateResults = function () {
		const search = normalize(input.value.trim());
		let visibleRows = 0;

		rows.forEach(function (row) {
			const matches = !search || normalize(row.dataset.searchText).includes(search);
			row.hidden = !matches;
			if (matches) visibleRows++;
		});

		clearButton.hidden = input.value.length === 0;
		emptyMessage.hidden = visibleRows > 0;
	};

	input.addEventListener("input", updateResults);
	clearButton.addEventListener("click", function () {
		input.value = "";
		input.focus();
		updateResults();
	});
});
