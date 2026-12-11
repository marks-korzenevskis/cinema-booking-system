const rangeContainer = document.getElementById("releaseYearRange");
const fromInput = document.getElementById("releaseYearFrom");
const toInput = document.getElementById("releaseYearTo");

const fromLabel = document.getElementById("releaseYearFromLabel");
const toLabel = document.getElementById("releaseYearToLabel");

const minYear = parseInt(fromInput.min);
const maxYear = parseInt(fromInput.max);

function updateReleaseYearRange(changedInput) {
    let from = parseInt(fromInput.value);
    let to = parseInt(toInput.value);

    // Prevent handles from crossing
    if (from > to) {
        if (changedInput === fromInput) {
            from = to;
            fromInput.value = from;
        } else {
            to = from;
            toInput.value = to;
        }
    }

    // Update labels
    fromLabel.textContent = from;
    toLabel.textContent = to;

    // Calculate positions using original boundaries
    const range = maxYear - minYear;

    const startPercent = ((from - minYear) / range) * 100;
    const endPercent = ((to - minYear) / range) * 100;

    // Update selected range visualization
    rangeContainer.style.setProperty(
        "--range-start",
        `${startPercent}%`
    );

    rangeContainer.style.setProperty(
        "--range-end",
        `${endPercent}%`
    );
}

fromInput.addEventListener("input", () => {
    updateReleaseYearRange(fromInput);
});

toInput.addEventListener("input", () => {
    updateReleaseYearRange(toInput);
});

updateReleaseYearRange();
