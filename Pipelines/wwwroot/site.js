document.querySelectorAll('[data-open]').forEach(button => {
    button.addEventListener('click', () => document.getElementById(button.dataset.open).showModal());
});
document.querySelectorAll('.filters select').forEach(select => {
    select.addEventListener('change', () => select.form.requestSubmit());
});
document.querySelectorAll('tr[data-link]').forEach(row => {
    row.addEventListener('click', event => {
        if (!event.target.closest('a') && !window.getSelection().toString()) row.querySelector('a').click();
    });
});
