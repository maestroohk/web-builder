import { onUndoKeys } from './studio.js';

let app;
let followed;

export function start(dotnet, editing) {
    app = dotnet;
    window.addEventListener('click', editing ? selectClicked : followAnchor, true);
    if (!editing) return;
    onUndoKeys(document, dotnet);
    window.addEventListener('resize', placeToolbar);
    // Keep the caret in the text while the toolbar is used.
    window.addEventListener('mousedown', event => event.target.closest('.wb-toolbar') && event.preventDefault(), true);
}

/** Scrolls a newly selected element into view and moves the toolbar to it. */
export function follow(selection) {
    placeToolbar();
    if (selection === followed) return;
    followed = selection;
    const target = selectedElement();
    if (!target) return;
    const box = target.getBoundingClientRect();
    if (box.bottom < 60 || box.top > innerHeight - 60) target.scrollIntoView({ behavior: 'smooth', block: 'start' });
}

const selectedElement = () => document.querySelector('[data-path][data-selected], [data-section][data-selected]');

/** In-page links need help because the document has a base address. */
function followAnchor(event) {
    const href = event.target.closest('a')?.getAttribute('href');
    if (!href?.startsWith('#')) return;
    event.preventDefault();
    if (href.length > 1) document.getElementById(href.slice(1))?.scrollIntoView({ behavior: 'smooth' });
}

function selectClicked(event) {
    if (event.target.closest('.wb-toolbar')) return;
    const field = event.target.closest('[data-path]');
    const section = event.target.closest('[data-section]');
    if (field || event.target.closest('a')) event.preventDefault();
    app.invokeMethodAsync('Select', section?.dataset.section ?? null, field?.dataset.path ?? null);
    if (field && section && !field.isContentEditable) edit(field, section.dataset.section);
}

/** Edits text in place, then puts the original text node back so Blazor's view of the page stays true. */
function edit(field, section) {
    const nodes = [...field.childNodes];
    const before = field.textContent;
    const path = field.dataset.path;

    field.contentEditable = 'plaintext-only';
    field.focus();

    const onKey = event => {
        event.stopPropagation();
        if (event.key === 'Escape') field.textContent = before;
        if (event.key === 'Enter' || event.key === 'Escape') {
            event.preventDefault();
            field.blur();
        }
    };
    const keepSpace = event => event.key === ' ' && event.preventDefault(); // a <summary> toggles on space

    field.addEventListener('keydown', onKey);
    field.addEventListener('keyup', keepSpace);
    field.addEventListener('blur', () => {
        const after = field.innerText.trim();
        field.removeEventListener('keydown', onKey);
        field.removeEventListener('keyup', keepSpace);
        field.removeAttribute('contenteditable');
        field.replaceChildren(...nodes);
        nodes[0].data = before;
        if (after !== before) app.invokeMethodAsync('Commit', section, path, after);
    }, { once: true });
}

function placeToolbar() {
    const toolbar = document.querySelector('.wb-toolbar');
    const target = document.querySelector('[data-path][data-selected]');
    if (!toolbar || !target) return;
    const box = target.getBoundingClientRect();
    const above = box.top + scrollY - toolbar.offsetHeight - 10;
    toolbar.style.top = `${above > 4 ? above : box.bottom + scrollY + 10}px`;
    toolbar.style.left = `${Math.max(8, Math.min(box.left, innerWidth - toolbar.offsetWidth - 8))}px`;
}
