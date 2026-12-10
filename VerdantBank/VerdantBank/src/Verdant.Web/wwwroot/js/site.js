// Copy-to-clipboard for buttons marked with data-copy.
document.querySelectorAll('[data-copy]').forEach(function (button) {
    button.addEventListener('click', function () {
        var text = button.getAttribute('data-copy');
        var original = button.textContent;
        navigator.clipboard.writeText(text).then(function () {
            button.textContent = 'Copied';
            setTimeout(function () { button.textContent = original; }, 1600);
        }, function () {
            button.textContent = 'Copy failed';
            setTimeout(function () { button.textContent = original; }, 1600);
        });
    });
});
