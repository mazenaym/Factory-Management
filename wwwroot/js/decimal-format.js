// Display strings never replace the precise values used by calculations or submission.
window.DecimalFormatting = {
    display: value => Number(value).toLocaleString('en-US', { minimumFractionDigits: 0, maximumFractionDigits: 2 }),
    input: value => Number(value).toLocaleString('en-US', { useGrouping: false, minimumFractionDigits: 0, maximumFractionDigits: 2 }),
    inputValue: element => element?.dataset.preciseValue ?? element?.value ?? ''
};
document.querySelectorAll('[data-decimal-input]').forEach(input => {
    input.value = input.dataset.displayValue ?? input.value;
    input.dataset.displayValue = input.value;
});
document.addEventListener('focusin', event => {
    const input = event.target;
    if (input.matches('[data-decimal-input]')) input.value = input.dataset.preciseValue;
});
document.addEventListener('input', event => {
    const input = event.target;
    if (input.matches('[data-decimal-input]')) input.dataset.preciseValue = input.value;
}, true);
document.addEventListener('focusout', event => {
    const input = event.target;
    if (!input.matches('[data-decimal-input]')) return;
    input.dataset.preciseValue = input.value;
    if (input.value !== '' && Number.isFinite(Number(input.value))) input.value = DecimalFormatting.input(input.value);
    input.dataset.displayValue = input.value;
});
// Restore before native validation and before other submit handlers read the form.
const restore = form => form.querySelectorAll('[data-decimal-input]').forEach(input => {
    if (input.value !== input.dataset.displayValue && document.activeElement !== input)
        input.dataset.preciseValue = input.value;
    input.value = input.dataset.preciseValue;
});
document.addEventListener('click', event => {
    const button = event.target.closest('button, input[type="submit"]');
    if (button?.form && button.type === 'submit') restore(button.form);
}, true);
document.addEventListener('submit', event => restore(event.target), true);
document.addEventListener('formdata', event => {
    event.target.querySelectorAll('[data-decimal-input]').forEach(input => {
        if (input.name && !input.disabled) event.formData.set(input.name, input.dataset.preciseValue);
    });
});

document.addEventListener('keydown', event => {
    if (event.key === 'Enter' && event.target.form && event.target.tagName === 'INPUT') restore(event.target.form);
}, true);
document.addEventListener('reset', event => {
    queueMicrotask(() => event.target.querySelectorAll('[data-decimal-input]').forEach(input => {
        input.dataset.preciseValue = input.defaultValue;
        if (input.value !== '') input.value = DecimalFormatting.input(input.value);
        input.dataset.displayValue = input.value;
    }));
});
