(function () {
  'use strict';

  const $ = (id) => document.getElementById(id);
  const surface = $('surface');
  const frame = $('device-frame');
  const emptyState = $('empty-state');

  let state = null;
  let nodes = new Map();
  let parents = new Map();
  let toolboxByType = new Map();
  let toolboxRendered = false;
  let toastTimer = null;

  const CONTAINER_TYPES = new Set([
    'ContentPage', 'TabbedPage', 'FlyoutPage', 'NavigationPage', 'Shell',
    'VerticalStackLayout', 'HorizontalStackLayout', 'Grid', 'AbsoluteLayout',
    'FlexLayout', 'ScrollView', 'Border', 'ContentView', 'Frame', 'StackLayout',
    'RefreshView', 'SwipeView',
  ]);

  function escapeHtml(value) {
    return String(value ?? '')
      .replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;')
      .replace(/"/g, '&quot;').replace(/'/g, '&#39;');
  }

  function cssColor(value) {
    if (!value) return 'transparent';
    const trimmed = String(value).trim();
    if (/^#[0-9a-fA-F]{3,8}$/.test(trimmed) || /^[a-zA-Z]+$/.test(trimmed)) return trimmed;
    return 'transparent';
  }

  function blurOnEnter(input) {
    input.addEventListener('keydown', (event) => {
      if (event.key === 'Enter') {
        event.preventDefault();
        input.blur();
      }
    });
  }

  function showToast(message, info) {
    const toast = $('toast');
    toast.textContent = message;
    toast.className = 'toast' + (info ? ' info' : '');
    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => toast.classList.add('hidden'), 3200);
  }

  async function post(path, body) {
    const response = await fetch(path, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body ?? {}),
    });
    const text = await response.text();
    let data;
    try { data = JSON.parse(text); } catch { data = { success: false, error: text || response.statusText }; }
    if (!response.ok) throw new Error(data.error || ('HTTP ' + response.status));
    return data;
  }

  function indexNode(node, parentId) {
    nodes.set(node.id, node);
    parents.set(node.id, parentId);
    for (const child of node.children) indexNode(child, node.id);
  }

  function applyState(newState) {
    state = newState;
    nodes = new Map();
    parents = new Map();
    indexNode(state.root, null);
    toolboxByType = new Map(state.toolbox.map((item) => [item.typeName, item]));
    if (!toolboxRendered || !$('toolbox').children.length) { renderToolbox(); toolboxRendered = true; }
    updateToolbar();
    renderCanvas();
    renderUiPreview();
    renderProperties();
    renderOutline();
    renderXaml();

    const size = `${Math.round(state.viewportWidth)}x${Math.round(state.viewportHeight)}`;
    const device = $('device');
    if ([...device.options].some((option) => option.value === size)) device.value = size;
  }

  async function sendControl(path, body) {
    try {
      const response = await post(path, body);
      if (!response.success) { showToast(response.error || 'Request failed'); return false; }
      if (response.payload) {
        try {
          const parsed = JSON.parse(response.payload);
          if (parsed && parsed.root) applyState(parsed);
        } catch { /* not a state payload */ }
      }
      return true;
    } catch (error) {
      showToast(error.message);
      return false;
    }
  }

  async function loadInitial() {
    try {
      const response = await fetch('/api/state');
      const data = await response.json();
      if (response.ok && data.success && data.payload) {
        const parsed = JSON.parse(data.payload);
        if (parsed && parsed.root) applyState(parsed);
      }
    } catch { /* no document yet */ }
  }

  function updateToolbar() {
    $('btn-undo').disabled = !state || !state.canUndo;
    $('btn-redo').disabled = !state || !state.canRedo;
    $('btn-delete').disabled = !state || state.selectedId === state.root.id;
    $('file-info').textContent = state?.filePath || (state ? 'Untitled' : 'No file');
    $('file-info').title = state?.filePath || '';
    const saveState = $('save-state');
    saveState.textContent = state ? (state.isDirty ? 'Modified' : 'Saved') : '';
    saveState.className = 'save-state' + (state && state.isDirty ? ' dirty' : '');
  }

  const SINGLE_CHILD_TYPES = new Set([
    'ContentPage', 'TabbedPage', 'FlyoutPage', 'NavigationPage', 'Shell',
    'ScrollView', 'Border', 'ContentView', 'Frame', 'RefreshView', 'SwipeView',
  ]);

  function isContainer(node) {
    if (!node) return false;
    const item = toolboxByType.get(node.typeName);
    return (item && item.acceptsChildren) || CONTAINER_TYPES.has(node.typeName);
  }

  function placementTarget(node) {
    let current = node;
    while (current) {
      if (!isContainer(current)) return null;
      if (!SINGLE_CHILD_TYPES.has(current.typeName)) return current;
      const child = current.children[0];
      if (!child) return current;
      current = child;
    }
    return null;
  }

  function findDropTarget(node) {
    let current = node;
    while (current) {
      const target = placementTarget(current);
      if (target) return target;
      const parentId = parents.get(current.id);
      current = parentId ? nodes.get(parentId) : null;
    }
    return state.root;
  }

  function nodeArea(node) {
    return node.bounds.width * node.bounds.height;
  }

  function renderCanvas() {
    if (!state) {
      frame.classList.add('hidden');
      emptyState.classList.remove('hidden');
      return;
    }
    frame.classList.remove('hidden');
    emptyState.classList.add('hidden');
    frame.style.width = state.viewportWidth + 'px';
    frame.style.height = state.viewportHeight + 'px';
    surface.style.width = state.viewportWidth + 'px';
    surface.style.height = state.viewportHeight + 'px';
    surface.innerHTML = '';
    renderNode(state.root, 0, null);
  }

  function renderNode(node, depth, parentId) {
    const el = document.createElement('div');
    const isLayout = isContainer(node);
    el.className = 'el el-' + node.typeName.toLowerCase() + (isLayout ? ' el-layout' : '') + ' selectable' + (node.id === state.selectedId ? ' selected' : '');
    el.dataset.id = node.id;
    el.dataset.parent = parentId || '';
    el.style.left = node.bounds.x + 'px';
    el.style.top = node.bounds.y + 'px';
    el.style.width = Math.max(0, node.bounds.width) + 'px';
    el.style.height = Math.max(0, node.bounds.height) + 'px';
    el.style.zIndex = String(depth + 1);
    decorateNode(el, node);
    if (node.id === state.selectedId) {
      for (const corner of ['nw', 'ne', 'sw', 'se']) {
        const handle = document.createElement('div');
        handle.className = 'handle ' + corner;
        handle.dataset.handle = corner;
        el.appendChild(handle);
      }
    }
    surface.appendChild(el);
    for (const child of node.children) renderNode(child, depth + 1, node.id);
  }

  function decorateNode(el, node) {
    const p = node.properties;
    const type = node.typeName;
    if (p.BackgroundColor && cssColor(p.BackgroundColor) !== 'transparent') el.style.background = cssColor(p.BackgroundColor);
    if (p.Opacity) el.style.opacity = p.Opacity;
    if (p.IsVisible === 'False') el.style.opacity = 0.25;
    if (p.Rotation) el.style.transform = `rotate(${p.Rotation}deg)`;

    const setTextStyle = () => {
      if (p.TextColor) el.style.color = cssColor(p.TextColor);
      if (p.FontSize) el.style.fontSize = p.FontSize + 'px';
      if (p.FontAttributes && p.FontAttributes !== 'None') {
        el.style.fontWeight = p.FontAttributes.includes('Bold') ? '700' : '400';
        el.style.fontStyle = p.FontAttributes.includes('Italic') ? 'italic' : 'normal';
      }
    };

    switch (type) {
      case 'ContentPage':
        if (!p.BackgroundColor) el.style.background = 'white';
        break;
      case 'Label':
        el.textContent = p.Text ?? '';
        setTextStyle();
        el.style.whiteSpace = 'pre-wrap';
        break;
      case 'Button':
        el.textContent = p.Text ?? 'Button';
        setTextStyle();
        if (p.CornerRadius) el.style.borderRadius = p.CornerRadius + 'px';
        break;
      case 'Entry':
        el.textContent = p.Text || p.Placeholder || 'Entry';
        if (!p.Text) el.style.color = '#8a8a95';
        break;
      case 'Editor':
        el.textContent = p.Text || p.Placeholder || 'Editor';
        if (!p.Text) el.style.color = '#8a8a95';
        break;
      case 'SearchBar':
        el.textContent = '🔍 ' + (p.Text || p.Placeholder || 'Search');
        break;
      case 'Picker':
        el.textContent = (p.Title || 'Picker') + ' ▾';
        break;
      case 'DatePicker':
        el.textContent = '📅 ' + (p.Date || 'Date');
        break;
      case 'TimePicker':
        el.textContent = '🕐 ' + (p.Time || 'Time');
        break;
      case 'CheckBox':
        el.textContent = p.IsChecked === 'False' ? '☐' : '☑';
        el.style.color = cssColor(p.Color || 'Black');
        el.style.fontSize = '20px';
        break;
      case 'RadioButton':
        el.textContent = (p.IsChecked === 'True' ? '◉ ' : '○ ') + (p.Content || 'RadioButton');
        break;
      case 'Switch': {
        const pill = document.createElement('div');
        pill.className = 'el-switch-pill';
        if (p.IsToggled === 'False') pill.style.background = '#c9c9d1';
        el.appendChild(pill);
        break;
      }
      case 'Slider': {
        const track = document.createElement('div');
        track.className = 'el-slider-track';
        el.appendChild(track);
        break;
      }
      case 'Stepper':
        el.textContent = '−  ' + (p.Value ?? '0') + '  +';
        break;
      case 'ActivityIndicator':
        el.textContent = '◌';
        el.style.fontSize = '24px';
        el.style.color = '#512bd4';
        break;
      case 'ProgressBar': {
        const fill = document.createElement('div');
        fill.className = 'el-progressbar-fill';
        const progress = Number.parseFloat(p.Progress ?? '0.5');
        fill.style.width = Math.max(0, Math.min(100, (Number.isFinite(progress) ? progress : 0.5) * 100)) + '%';
        el.appendChild(fill);
        break;
      }
      case 'BoxView':
        el.style.background = cssColor(p.Color || 'CornflowerBlue');
        break;
      case 'Image':
      case 'ImageButton': {
        const source = (p.Source || '').trim();
        const placeholder = '<span class="icon">🖼</span><span>' + escapeHtml(source || 'image') + '</span>';
        if (!source || source.startsWith('{')) {
          el.innerHTML = placeholder;
          break;
        }
        const img = document.createElement('img');
        img.className = 'el-image-img';
        img.alt = source;
        const aspect = p.Aspect || 'AspectFit';
        img.style.objectFit = aspect === 'AspectFill' ? 'cover' : aspect === 'Fill' ? 'fill' : aspect === 'None' ? 'none' : 'contain';
        img.addEventListener('load', () => {
          el.style.background = 'transparent';
          el.style.border = 'none';
          el.style.padding = '0';
        });
        img.addEventListener('error', () => {
          el.innerHTML = placeholder;
        });
        img.src = '/api/image?source=' + encodeURIComponent(source);
        el.innerHTML = '';
        el.appendChild(img);
        break;
      }
      case 'WebView':
        el.textContent = '🌐 ' + (p.Source || 'WebView');
        break;
      case 'GraphicsView':
        el.textContent = p.Drawable ? 'Graphics: ' + p.Drawable : 'GraphicsView';
        break;
      case 'CollectionView':
      case 'ListView':
      case 'CarouselView':
        el.textContent = type + (p.ItemsSource ? ' · ' + p.ItemsSource : '');
        break;
      case 'IndicatorView':
        el.textContent = '● ● ●';
        el.style.color = cssColor(p.SelectedIndicatorColor || 'CornflowerBlue');
        break;
      case 'Rectangle':
      case 'RoundRectangle':
        el.style.background = cssColor(p.Fill || 'CornflowerBlue');
        if (p.Stroke) el.style.border = `${p.StrokeThickness || 1}px solid ${cssColor(p.Stroke)}`;
        if (type === 'RoundRectangle') el.style.borderRadius = (p.CornerRadius || 12) + 'px';
        break;
      case 'Ellipse':
        el.style.background = cssColor(p.Fill || 'CornflowerBlue');
        if (p.Stroke) el.style.border = `${p.StrokeThickness || 1}px solid ${cssColor(p.Stroke)}`;
        el.style.borderRadius = '50%';
        break;
      case 'Line':
        el.style.background = cssColor(p.Stroke || 'Black');
        el.style.height = '2px';
        break;
      case 'Path':
      case 'Polygon':
      case 'Polyline':
        el.style.background = cssColor(p.Fill || 'transparent');
        if (p.Stroke) el.style.border = `${p.StrokeThickness || 1}px solid ${cssColor(p.Stroke)}`;
        break;
      default:
        break;
    }
  }

  function findMovedIds(id) {
    const result = [id];
    const stack = [id];
    while (stack.length) {
      const current = stack.pop();
      for (const [childId, parentId] of parents) {
        if (parentId === current) { result.push(childId); stack.push(childId); }
      }
    }
    return result;
  }

  surface.addEventListener('mousedown', (event) => {
    const el = event.target.closest('.el');
    if (!el) return;
    if (event.target.classList.contains('handle')) {
      startResize(event, el);
      return;
    }
    event.preventDefault();
    const id = el.dataset.id;
    const node = nodes.get(id);
    if (!node) return;
    const startX = event.clientX;
    const startY = event.clientY;
    const movedIds = findMovedIds(id);
    let moved = false;

    const onMove = (moveEvent) => {
      const dx = moveEvent.clientX - startX;
      const dy = moveEvent.clientY - startY;
      if (!moved && Math.hypot(dx, dy) < 4) return;
      moved = true;
      for (const movedId of movedIds) {
        const div = surface.querySelector(`.el[data-id="${movedId}"]`);
        if (div) div.style.transform = `translate(${dx}px, ${dy}px)`;
      }
    };

    const onUp = async (upEvent) => {
      window.removeEventListener('mousemove', onMove);
      window.removeEventListener('mouseup', onUp);
      const dx = upEvent.clientX - startX;
      const dy = upEvent.clientY - startY;
      if (moved) await sendControl('/api/moveBy', { elementId: id, dx, dy });
      else await sendControl('/api/select', { elementId: id });
    };

    window.addEventListener('mousemove', onMove);
    window.addEventListener('mouseup', onUp);
  });

  surface.addEventListener('mousedown', (event) => {
    if (event.target === surface) {
      event.preventDefault();
      sendControl('/api/select', { elementId: state ? state.root.id : null });
    }
  });

  function startResize(event, el) {
    event.stopPropagation();
    event.preventDefault();
    const id = el.dataset.id;
    const node = nodes.get(id);
    if (!node) return;
    const handle = event.target.dataset.handle;
    const startX = event.clientX;
    const startY = event.clientY;
    const startWidth = node.bounds.width;
    const startHeight = node.bounds.height;
    let lastWidth = startWidth;
    let lastHeight = startHeight;
    let lastDx = 0;
    let lastDy = 0;

    const onMove = (moveEvent) => {
      const dx = moveEvent.clientX - startX;
      const dy = moveEvent.clientY - startY;
      let width = startWidth;
      let height = startHeight;
      if (handle.includes('e')) width = Math.max(8, startWidth + dx);
      if (handle.includes('w')) width = Math.max(8, startWidth - dx);
      if (handle.includes('s')) height = Math.max(8, startHeight + dy);
      if (handle.includes('n')) height = Math.max(8, startHeight - dy);
      lastWidth = width;
      lastHeight = height;
      lastDx = handle.includes('w') ? startWidth - width : 0;
      lastDy = handle.includes('n') ? startHeight - height : 0;
      el.style.width = width + 'px';
      el.style.height = height + 'px';
      if (handle.includes('w')) el.style.left = (node.bounds.x + lastDx) + 'px';
      if (handle.includes('n')) el.style.top = (node.bounds.y + lastDy) + 'px';
    };

    const onUp = async () => {
      window.removeEventListener('mousemove', onMove);
      window.removeEventListener('mouseup', onUp);
      await sendControl('/api/resize', { elementId: id, width: lastWidth, height: lastHeight, dx: lastDx, dy: lastDy });
    };

    window.addEventListener('mousemove', onMove);
    window.addEventListener('mouseup', onUp);
  }

  let suppressToolboxClick = false;

  function beginToolboxDrag(event, item) {
    if (event.button !== 0 || !state) return;
    event.preventDefault();
    const startX = event.clientX;
    const startY = event.clientY;
    let ghost = null;
    let dragging = false;

    const onMove = (moveEvent) => {
      const dx = moveEvent.clientX - startX;
      const dy = moveEvent.clientY - startY;
      if (!dragging && Math.hypot(dx, dy) < 4) return;
      if (!dragging) {
        dragging = true;
        suppressToolboxClick = true;
        ghost = document.createElement('div');
        ghost.className = 'toolbox-ghost';
        ghost.textContent = item.displayName;
        document.body.appendChild(ghost);
      }
      ghost.style.left = moveEvent.clientX + 'px';
      ghost.style.top = moveEvent.clientY + 'px';
    };

    const onUp = async (upEvent) => {
      window.removeEventListener('mousemove', onMove);
      window.removeEventListener('mouseup', onUp);
      if (ghost) ghost.remove();
      if (!dragging) return;
      const rect = surface.getBoundingClientRect();
      const x = upEvent.clientX - rect.left;
      const y = upEvent.clientY - rect.top;
      if (x >= 0 && y >= 0 && x <= rect.width && y <= rect.height) {
        const target = findDropTarget(hitNodeAt(x, y, true) || state.root);
        await insertFromToolbox(item, target.id, x, y);
      }
      setTimeout(() => { suppressToolboxClick = false; }, 0);
    };

    window.addEventListener('mousemove', onMove);
    window.addEventListener('mouseup', onUp);
  }

  function renderToolbox() {
    if (!state) return;
    const container = $('toolbox');
    const search = $('toolbox-search').value.trim().toLowerCase();
    container.innerHTML = '';
    const categories = [...new Set(state.toolbox.map((item) => item.category))];
    for (const category of categories) {
      const items = state.toolbox.filter((item) =>
        item.category === category &&
        (!search || item.displayName.toLowerCase().includes(search) || item.typeName.toLowerCase().includes(search)));
      if (!items.length) continue;
      const header = document.createElement('div');
      header.className = 'toolbox-category';
      header.textContent = category;
      container.appendChild(header);
      for (const item of items) {
        const div = document.createElement('div');
        div.className = 'toolbox-item';
        div.draggable = false;
        div.title = item.typeName;
        div.innerHTML = `<span class="glyph">${escapeHtml(item.glyph)}</span><span class="name">${escapeHtml(item.displayName)}</span>`;
        div.addEventListener('mousedown', (event) => beginToolboxDrag(event, item));
        div.addEventListener('click', () => {
          if (!suppressToolboxClick) insertFromToolbox(item);
        });
        container.appendChild(div);
      }
    }
  }

  function hitNodeAt(x, y, requireContainer) {
    let best = null;
    for (const node of nodes.values()) {
      const b = node.bounds;
      if (x < b.x || y < b.y || x > b.x + b.width || y > b.y + b.height) continue;
      if (requireContainer && !isContainer(node)) continue;
      if (!best || nodeArea(node) < nodeArea(best)) best = node;
    }
    return best;
  }

  async function insertFromToolbox(item, explicitParentId, x, y) {
    if (!state) return;
    const selected = nodes.get(state.selectedId);
    let parentId = explicitParentId;
    if (!parentId) {
      if (selected && isContainer(selected)) parentId = selected.id;
      else if (selected && parents.get(selected.id)) parentId = parents.get(selected.id);
      else parentId = state.root.id;
    }
    const body = { parentId, typeName: item.typeName };
    if (typeof x === 'number' && typeof y === 'number') {
      body.x = x;
      body.y = y;
    }
    await sendControl('/api/insert', body);
  }

  function renderProperties() {
    const box = $('properties');
    const info = $('selection-info');
    box.innerHTML = '';
    info.innerHTML = '';
    if (!state) { $('events').innerHTML = ''; return; }
    const node = nodes.get(state.selectedId);
    if (!node) { info.textContent = 'Nothing selected'; $('events').innerHTML = ''; return; }

    info.innerHTML = `<strong>${escapeHtml(node.typeName)}</strong>${node.name ? ' · ' + escapeHtml(node.name) : ''}
      <div class="prop-row" style="margin-top:8px">
        <label for="name-input">x:Name</label>
        <input id="name-input" type="text" value="${escapeHtml(node.name || '')}" placeholder="(none)">
      </div>`;
    const nameInput = $('name-input');
    nameInput.addEventListener('change', () => {
      sendControl('/api/property', { elementId: node.id, name: 'x:Name', value: nameInput.value.trim() });
    });

    const groups = new Map();
    for (const descriptor of state.properties) {
      if (isCommandName(descriptor.name)) continue;
      if (!groups.has(descriptor.category)) groups.set(descriptor.category, []);
      groups.get(descriptor.category).push(descriptor);
    }

    for (const [category, descriptors] of groups) {
      const header = document.createElement('div');
      header.className = 'prop-category';
      header.textContent = category;
      box.appendChild(header);
      for (const descriptor of descriptors) {
        box.appendChild(createPropertyRow(node, descriptor));
      }
    }

    renderEvents(node);
  }

  const EVENT_NAMES = /^(Clicked|Pressed|Released|Tapped|DoubleTapped|TextChanged|Completed|EntryCompleted|SearchButtonPressed|SelectionChanged|SelectedIndexChanged|CheckedChanged|Toggled|ValueChanged|DragStarted|DragCompleted|DateSelected|TimeSelected|Appearing|Disappearing|Navigating|Navigated|Loaded|Unloaded|SizeChanged|Focused|Unfocused|ItemTapped|ItemSelected|PositionChanged|CurrentItemChanged|Refreshing|RemainingItemsThresholdReached|DragStarting|DropCompleted|DragOver|DragLeave|PropertyChanged|ChildAdded|ChildRemoved|Scrolled|Zoomed|PanUpdated|PinchUpdated|Swiped)$/i;
  const COMMON_EVENTS = ['Loaded', 'Unloaded', 'SizeChanged'];
  const CONTROL_EVENTS = {
    ContentPage: ['Appearing', 'Disappearing', 'Loaded', 'Unloaded'],
    TabbedPage: ['Appearing', 'Disappearing', 'Loaded', 'Unloaded'],
    FlyoutPage: ['Appearing', 'Disappearing', 'Loaded', 'Unloaded'],
    NavigationPage: ['Appearing', 'Disappearing', 'Loaded', 'Unloaded'],
    Shell: ['Appearing', 'Disappearing', 'Loaded', 'Unloaded'],
    Button: ['Clicked', 'Pressed', 'Released'],
    ImageButton: ['Clicked', 'Pressed', 'Released'],
    Entry: ['TextChanged', 'Completed'],
    Editor: ['TextChanged', 'Completed'],
    SearchBar: ['TextChanged', 'SearchButtonPressed'],
    CheckBox: ['CheckedChanged'],
    Switch: ['Toggled'],
    Slider: ['ValueChanged', 'DragStarted', 'DragCompleted'],
    Stepper: ['ValueChanged'],
    DatePicker: ['DateSelected'],
    Picker: ['SelectedIndexChanged'],
    CollectionView: ['SelectionChanged', 'Scrolled', 'RemainingItemsThresholdReached'],
    ListView: ['ItemTapped', 'ItemSelected', 'Refreshing', 'Scrolled'],
    CarouselView: ['PositionChanged', 'CurrentItemChanged'],
    RefreshView: ['Refreshing'],
    WebView: ['Navigating', 'Navigated'],
    SwipeView: ['SwipeStarted', 'SwipeChanging', 'SwipeEnded'],
  };
  const rememberedEvents = new Map();
  const ANIMATIONS = [
    { name: 'FadeTo', target: 'Opacity', hint: 'Target opacity from 0 to 1.' },
    { name: 'TranslateTo', target: 'X, Y', hint: 'Target X and Y offset in pixels, for example 0, 100.' },
    { name: 'RotateTo', target: 'Degrees', hint: 'Target Z rotation in degrees.' },
    { name: 'RotateXTo', target: 'Degrees', hint: 'Target X rotation in degrees.' },
    { name: 'RotateYTo', target: 'Degrees', hint: 'Target Y rotation in degrees.' },
    { name: 'ScaleTo', target: 'Scale', hint: 'Target scale factor.' },
    { name: 'ScaleXTo', target: 'Scale X', hint: 'Target X scale factor.' },
    { name: 'ScaleYTo', target: 'Scale Y', hint: 'Target Y scale factor.' },
    { name: 'RelScaleTo', target: 'Scale change', hint: 'Relative scale change, for example 0.5.' },
    { name: 'RelRotateTo', target: 'Degree change', hint: 'Relative rotation change in degrees, for example 90.' },
    { name: 'LayoutTo', target: 'X, Y, Width, Height', hint: 'Target bounds in pixels, for example 0, 0, 200, 80.' },
    { name: 'CancelAnimations', target: '', hint: 'Stop animations and reset the preview.' },
  ];
  const EASINGS = ['Linear', 'SinIn', 'SinOut', 'SinInOut', 'CubicIn', 'CubicOut', 'CubicInOut', 'BounceIn', 'BounceOut', 'SpringIn', 'SpringOut'];
  const EASING_CSS = {
    Linear: 'linear', SinIn: 'cubic-bezier(0.12, 0, 0.39, 0)', SinOut: 'cubic-bezier(0.61, 1, 0.88, 1)',
    SinInOut: 'ease-in-out', CubicIn: 'cubic-bezier(0.32, 0, 0.67, 0)', CubicOut: 'cubic-bezier(0.33, 1, 0.68, 1)',
    CubicInOut: 'cubic-bezier(0.65, 0, 0.35, 1)', BounceIn: 'cubic-bezier(0.36, 0, 0.66, -0.56)', BounceOut: 'cubic-bezier(0.34, 1.56, 0.64, 1)',
    SpringIn: 'cubic-bezier(0.5, 0, 0.75, 0)', SpringOut: 'cubic-bezier(0.22, 1, 0.36, 1)',
  };
  let animationChoice = '';
  let animationTarget = '';
  let animationDuration = '';
  let animationEasing = '';

  function isCommandName(name) {
    return name.endsWith('Command') || name.endsWith('CommandParameter');
  }

  function animationNumbers(value, count) {
    const parts = value.split(',').map((part) => Number.parseFloat(part.trim()));
    return parts.length === count && parts.every((part) => Number.isFinite(part)) ? parts : null;
  }

  function renderAnimationPreview(node, animation, target, duration, easing) {
    if (!animation) {
      showToast('Select an animation');
      return;
    }
    if (animation.name === 'CancelAnimations') {
      renderCanvas();
      showToast('Animations cancelled', true);
      return;
    }

    const raw = target.trim();
    const values = animationNumbers(raw, animation.name === 'TranslateTo' || animation.name === 'LayoutTo' ? (animation.name === 'LayoutTo' ? 4 : 2) : 1);
    if (!values) {
      showToast(`Enter ${animation.target} for ${animation.name}`);
      return;
    }

    renderCanvas();
    const el = surface.querySelector(`.el[data-id="${node.id}"]`);
    if (!el) return;

    const ms = Math.max(0, Number.parseFloat(duration) || 250);
    const cssEase = EASING_CSS[easing] || 'ease';
    let opacity = null;
    let transform = null;
    let box = null;
    switch (animation.name) {
      case 'FadeTo': opacity = Math.max(0, Math.min(1, values[0])); break;
      case 'TranslateTo': transform = `translate(${values[0]}px, ${values[1]}px)`; break;
      case 'RotateTo': transform = `rotate(${values[0]}deg)`; break;
      case 'RotateXTo': transform = `perspective(600px) rotateX(${values[0]}deg)`; break;
      case 'RotateYTo': transform = `perspective(600px) rotateY(${values[0]}deg)`; break;
      case 'ScaleTo': transform = `scale(${values[0]})`; break;
      case 'ScaleXTo': transform = `scaleX(${values[0]})`; break;
      case 'ScaleYTo': transform = `scaleY(${values[0]})`; break;
      case 'RelScaleTo': transform = `scale(${(Number.parseFloat(node.properties.Scale ?? '1') || 1) + values[0]})`; break;
      case 'RelRotateTo': transform = `rotate(${(Number.parseFloat(node.properties.Rotation ?? '0') || 0) + values[0]}deg)`; break;
      case 'LayoutTo': box = values; break;
      default: break;
    }

    const transition = [`opacity ${ms}ms ${cssEase}`, `transform ${ms}ms ${cssEase}`, `left ${ms}ms ${cssEase}`, `top ${ms}ms ${cssEase}`, `width ${ms}ms ${cssEase}`, `height ${ms}ms ${cssEase}`].join(', ');
    el.style.transition = transition;
    void el.offsetWidth;
    requestAnimationFrame(() => {
      if (opacity !== null) el.style.opacity = String(opacity);
      if (transform !== null) el.style.transform = transform;
      if (box !== null) {
        el.style.left = box[0] + 'px';
        el.style.top = box[1] + 'px';
        el.style.width = Math.max(0, box[2]) + 'px';
        el.style.height = Math.max(0, box[3]) + 'px';
      }
    });
  }

  function renderAnimationSection(box, node) {
    const header = document.createElement('div');
    header.className = 'prop-category';
    header.textContent = 'Animation';
    box.appendChild(header);

    const animationRow = document.createElement('div');
    animationRow.className = 'prop-row';
    const animationLabel = document.createElement('label');
    animationLabel.textContent = 'Animation';
    animationRow.appendChild(animationLabel);
    const animationSelect = document.createElement('select');
    const blankAnimation = document.createElement('option');
    blankAnimation.value = '';
    animationSelect.appendChild(blankAnimation);
    for (const item of ANIMATIONS) {
      const option = document.createElement('option');
      option.value = item.name;
      option.textContent = item.name;
      animationSelect.appendChild(option);
    }
    animationSelect.value = animationChoice;
    animationRow.appendChild(animationSelect);
    box.appendChild(animationRow);

    const targetRow = document.createElement('div');
    targetRow.className = 'prop-row';
    const targetLabel = document.createElement('label');
    targetRow.appendChild(targetLabel);
    const targetInput = document.createElement('input');
    targetInput.type = 'text';
    targetInput.value = animationTarget;
    targetRow.appendChild(targetInput);
    box.appendChild(targetRow);

    const durationRow = document.createElement('div');
    durationRow.className = 'prop-row';
    const durationLabel = document.createElement('label');
    durationLabel.textContent = 'Duration (ms)';
    durationRow.appendChild(durationLabel);
    const durationInput = document.createElement('input');
    durationInput.type = 'number';
    durationInput.min = '0';
    durationInput.step = '50';
    durationInput.value = animationDuration;
    durationRow.appendChild(durationInput);
    box.appendChild(durationRow);

    const easingRow = document.createElement('div');
    easingRow.className = 'prop-row';
    const easingLabel = document.createElement('label');
    easingLabel.textContent = 'Easing';
    easingRow.appendChild(easingLabel);
    const easingSelect = document.createElement('select');
    const blankEasing = document.createElement('option');
    blankEasing.value = '';
    easingSelect.appendChild(blankEasing);
    for (const easing of EASINGS) {
      const option = document.createElement('option');
      option.value = easing;
      option.textContent = easing;
      easingSelect.appendChild(option);
    }
    easingSelect.value = animationEasing;
    easingRow.appendChild(easingSelect);
    box.appendChild(easingRow);

    const hint = document.createElement('div');
    hint.className = 'animation-hint';
    box.appendChild(hint);
    const syncAnimation = () => {
      const current = ANIMATIONS.find((item) => item.name === animationSelect.value);
      targetLabel.textContent = current && current.target ? current.target : 'Target';
      targetInput.disabled = !current || !current.target;
      hint.textContent = current ? current.hint : 'Select an animation.';
    };
    syncAnimation();

    animationSelect.addEventListener('change', () => {
      animationChoice = animationSelect.value;
      animationTarget = '';
      targetInput.value = '';
      syncAnimation();
    });
    targetInput.addEventListener('input', () => { animationTarget = targetInput.value; });
    durationInput.addEventListener('input', () => { animationDuration = durationInput.value; });
    easingSelect.addEventListener('change', () => { animationEasing = easingSelect.value; });

    const actions = document.createElement('div');
    actions.className = 'animation-actions';
    const previewButton = document.createElement('button');
    previewButton.className = 'primary';
    previewButton.textContent = 'Preview';
    previewButton.addEventListener('click', () => {
      const current = ANIMATIONS.find((item) => item.name === animationSelect.value);
      renderAnimationPreview(node, current, targetInput.value, durationInput.value, easingSelect.value);
    });
    const resetButton = document.createElement('button');
    resetButton.textContent = 'Reset';
    resetButton.addEventListener('click', () => renderCanvas());
    actions.appendChild(previewButton);
    actions.appendChild(resetButton);
    box.appendChild(actions);
  }

  function renderEvents(node) {
    const box = $('events');
    box.innerHTML = '';
    const info = document.createElement('div');
    info.className = 'selection-info';
    info.innerHTML = `<strong>${escapeHtml(node.typeName)}</strong>${node.name ? ' · ' + escapeHtml(node.name) : ''}`;
    box.appendChild(info);
    const header = document.createElement('div');
    header.className = 'prop-category';
    header.textContent = 'Events and commands';
    box.appendChild(header);

    const rows = [];
    const seen = new Set();
    const addRow = (name) => {
      if (seen.has(name)) return;
      seen.add(name);
      rows.push([name, node.properties[name] ?? '']);
    };

    const remembered = rememberedEvents.get(node.id) || new Set();
    for (const [name, value] of Object.entries(node.properties)) {
      if (EVENT_NAMES.test(name)) {
        remembered.add(name);
        addRow(name);
      }
    }
    rememberedEvents.set(node.id, remembered);
    for (const name of remembered) addRow(name);
    for (const name of (CONTROL_EVENTS[node.typeName] || COMMON_EVENTS)) addRow(name);

    const commandNames = new Set();
    for (const descriptor of state.properties) {
      if (isCommandName(descriptor.name)) commandNames.add(descriptor.name);
    }
    for (const name of Object.keys(node.properties)) {
      if (isCommandName(name)) commandNames.add(name);
    }
    for (const name of commandNames) addRow(name);

    if (!rows.length) {
      const empty = document.createElement('div');
      empty.className = 'event-empty';
      empty.textContent = 'No events or commands on this element.';
      box.appendChild(empty);
    } else {
      for (const [name, value] of rows) {
        const row = document.createElement('div');
        row.className = 'prop-row event-row';
        const label = document.createElement('label');
        label.textContent = name;
        label.title = name;
        row.appendChild(label);
        const input = document.createElement('input');
        input.type = 'text';
        input.value = value;
        input.addEventListener('change', () => {
          sendControl('/api/property', { elementId: node.id, name, value: input.value.trim() });
        });
        blurOnEnter(input);
        row.appendChild(input);
        box.appendChild(row);
      }
    }
    renderAnimationSection(box, node);
  }

  function createPropertyRow(node, descriptor) {
    const row = document.createElement('div');
    row.className = 'prop-row';
    const label = document.createElement('label');
    label.textContent = descriptor.name;
    label.title = descriptor.name;
    row.appendChild(label);

    const rawValue = node.properties[descriptor.name] ?? descriptor.defaultValue ?? '';
    const isBinding = /^\{Binding\b/.test(String(rawValue).trim());
    const bindingValue = isBinding ? String(rawValue).trim() : '';
    const value = isBinding ? '' : rawValue;
    const fields = document.createElement('div');
    fields.className = 'prop-fields';
    row.appendChild(fields);

    let input;
    let valueControl;
    if (descriptor.kind === 'Bool') {
      input = document.createElement('input');
      input.type = 'checkbox';
      input.checked = value === 'True';
      valueControl = input;
    } else if (descriptor.kind === 'Enum') {
      input = document.createElement('select');
      const options = descriptor.enumValues || [];
      for (const option of options) {
        const element = document.createElement('option');
        element.value = option;
        element.textContent = option;
        input.appendChild(element);
      }
      if (value && !options.includes(value)) {
        const element = document.createElement('option');
        element.value = value;
        element.textContent = value;
        input.appendChild(element);
      }
      input.value = value;
      valueControl = input;
    } else if (descriptor.kind === 'Number') {
      input = document.createElement('input');
      input.type = 'number';
      input.step = 'any';
      input.value = value;
      valueControl = input;
    } else if (descriptor.kind === 'Color') {
      input = document.createElement('input');
      input.type = 'text';
      input.value = value;
      const wrap = document.createElement('div');
      wrap.className = 'prop-value';
      const swatch = document.createElement('span');
      swatch.className = 'prop-swatch';
      swatch.style.background = cssColor(value || descriptor.defaultValue || '');
      wrap.appendChild(swatch);
      wrap.appendChild(input);
      valueControl = wrap;
    } else {
      input = document.createElement('input');
      input.type = 'text';
      input.value = value;
      input.placeholder = descriptor.defaultValue || '';
      valueControl = input;
    }
    fields.appendChild(valueControl);

    const bindingLine = document.createElement('div');
    bindingLine.className = 'binding-line';
    const bindingLabel = document.createElement('label');
    bindingLabel.className = 'binding-toggle';
    const bindingCheck = document.createElement('input');
    bindingCheck.type = 'checkbox';
    bindingCheck.className = 'binding-check';
    bindingLabel.appendChild(bindingCheck);
    bindingLabel.appendChild(document.createTextNode('Binding'));
    bindingLine.appendChild(bindingLabel);
    const bindingInput = document.createElement('input');
    bindingInput.type = 'text';
    bindingInput.className = 'binding-input';
    bindingInput.value = bindingValue;
    bindingInput.title = `Binding for ${descriptor.name}, for example {Binding ${descriptor.name}}`;
    bindingLine.appendChild(bindingInput);
    fields.appendChild(bindingLine);

    const literalValue = () => input.type === 'checkbox'
      ? (input.checked ? 'True' : 'False')
      : input.value.trim();
    let hadBinding = isBinding;
    const setBindingMode = (bindingMode) => {
      bindingCheck.checked = bindingMode;
      input.disabled = bindingMode;
      bindingInput.disabled = !bindingMode;
      valueControl.classList.toggle('binding-disabled', bindingMode);
    };
    setBindingMode(isBinding);

    input.addEventListener('change', () => {
      bindingInput.value = '';
      hadBinding = false;
      setBindingMode(false);
      sendControl('/api/property', { elementId: node.id, name: descriptor.name, value: literalValue() });
    });
    bindingCheck.addEventListener('change', () => {
      if (bindingCheck.checked) {
        setBindingMode(true);
        bindingInput.focus();
        return;
      }

      bindingInput.value = '';
      setBindingMode(false);
      if (hadBinding) {
        hadBinding = false;
        sendControl('/api/property', { elementId: node.id, name: descriptor.name, value: literalValue() });
      }
    });
    bindingInput.addEventListener('change', () => {
      let valueText = bindingInput.value.trim();
      if (!valueText) {
        bindingInput.value = '';
        setBindingMode(false);
        if (hadBinding) {
          hadBinding = false;
          sendControl('/api/property', { elementId: node.id, name: descriptor.name, value: literalValue() });
        }
        return;
      }

      if (!valueText.startsWith('{')) valueText = '{Binding ' + valueText + '}';
      hadBinding = true;
      setBindingMode(true);
      sendControl('/api/property', { elementId: node.id, name: descriptor.name, value: valueText });
    });
    blurOnEnter(input);
    blurOnEnter(bindingInput);
    return row;
  }

  function renderOutline() {
    const outline = $('outline');
    outline.innerHTML = '';
    if (!state) return;
    const addNode = (node, depth) => {
      const row = document.createElement('div');
      row.className = 'outline-node' + (node.id === state.selectedId ? ' selected' : '');
      row.style.paddingLeft = (6 + depth * 14) + 'px';
      const item = toolboxByType.get(node.typeName);
      row.innerHTML = `<span class="glyph">${escapeHtml(item ? item.glyph : '▢')}</span><span>${escapeHtml(node.typeName)}</span>${node.name ? `<span class="tag">${escapeHtml(node.name)}</span>` : ''}`;
      row.addEventListener('click', () => sendControl('/api/select', { elementId: node.id }));
      outline.appendChild(row);
      for (const child of node.children) addNode(child, depth + 1);
    };
    addNode(state.root, 0);
  }

  function renderXaml() {
    const text = state ? state.xaml : '';
    $('xaml-editor').value = text;
  }

  function renderUiPreview() {
    const host = $('ui-preview');
    if (!host) return;
    host.innerHTML = '';
    if (!state) return;
    const available = 284;
    const scale = Math.min(1, available / Math.max(1, state.viewportWidth));
    const stage = document.createElement('div');
    stage.className = 'ui-preview-stage';
    stage.style.width = Math.round(state.viewportWidth * scale) + 'px';
    stage.style.height = Math.round(state.viewportHeight * scale) + 'px';
    const screen = document.createElement('div');
    screen.className = 'ui-preview-screen';
    screen.style.width = state.viewportWidth + 'px';
    screen.style.height = state.viewportHeight + 'px';
    screen.style.transform = 'scale(' + scale + ')';
    screen.style.transformOrigin = 'top left';
    renderPreviewNode(screen, state.root, 0);
    stage.appendChild(screen);
    host.appendChild(stage);
  }

  function renderPreviewNode(parent, node, depth) {
    const el = document.createElement('div');
    const isLayout = isContainer(node);
    el.className = 'el el-' + node.typeName.toLowerCase() + (isLayout ? ' el-layout' : '');
    el.style.left = node.bounds.x + 'px';
    el.style.top = node.bounds.y + 'px';
    el.style.width = Math.max(0, node.bounds.width) + 'px';
    el.style.height = Math.max(0, node.bounds.height) + 'px';
    el.style.zIndex = String(depth + 1);
    decorateNode(el, node);
    parent.appendChild(el);
    for (const child of node.children) renderPreviewNode(el, child, depth + 1);
  }

  const toolboxPanel = document.querySelector('.toolbox-panel');
  const inspectorPanel = document.querySelector('.inspector-panel');
  const narrowQuery = window.matchMedia('(max-width: 900px)');
  const drawerTabs = $('drawer-tabs');
  const uiPanel = $('ui-panel');
  let activeDrawerTab = 'toolbox';
  let drawerOpen = false;

  function setPanelVisible(panel, button, visible) {
    panel.classList.toggle('open', visible);
    button.classList.toggle('active', visible);
    if (visible) {
      const otherPanel = panel === toolboxPanel ? inspectorPanel : toolboxPanel;
      const otherButton = panel === toolboxPanel ? $('btn-inspector') : $('btn-toolbox');
      otherPanel.classList.remove('open');
      otherButton.classList.remove('active');
    }
  }

  function setInspectorTab(name) {
    document.querySelectorAll('.inspector-panel .tab').forEach((t) => t.classList.toggle('active', t.dataset.tab === name));
    document.querySelectorAll('.inspector-panel .tab-body').forEach((body) => {
      body.classList.toggle('active', body.id === 'tab-' + name);
    });
  }

  function syncDrawerTabs() {
    drawerTabs.querySelectorAll('.drawer-tab').forEach((tab) => {
      tab.classList.toggle('active', tab.dataset.drawer === activeDrawerTab);
    });
  }

  function showDrawerTab(name) {
    activeDrawerTab = name;
    drawerOpen = true;
    drawerTabs.classList.add('open');
    toolboxPanel.classList.toggle('open', name === 'toolbox');
    uiPanel.classList.toggle('open', name === 'ui');
    const isInspector = name !== 'toolbox' && name !== 'ui';
    inspectorPanel.classList.toggle('open', isInspector);
    $('btn-toolbox').classList.add('active');
    syncDrawerTabs();
    if (isInspector) setInspectorTab(name);
    if (name === 'ui') renderUiPreview();
  }

  function closeDrawer() {
    drawerOpen = false;
    drawerTabs.classList.remove('open');
    toolboxPanel.classList.remove('open');
    uiPanel.classList.remove('open');
    inspectorPanel.classList.remove('open');
    $('btn-toolbox').classList.remove('active');
  }

  drawerTabs.querySelectorAll('.drawer-tab').forEach((tab) => {
    tab.addEventListener('click', () => showDrawerTab(tab.dataset.drawer));
  });

  $('btn-toolbox').addEventListener('click', () => {
    if (narrowQuery.matches) {
      if (drawerOpen) closeDrawer(); else showDrawerTab(activeDrawerTab);
      return;
    }
    setPanelVisible(toolboxPanel, $('btn-toolbox'), !toolboxPanel.classList.contains('open'));
  });
  $('btn-inspector').addEventListener('click', () => setPanelVisible(inspectorPanel, $('btn-inspector'), !inspectorPanel.classList.contains('open')));

  $('toolbox-search').addEventListener('input', renderToolbox);
  $('btn-undo').addEventListener('click', () => sendControl('/api/undo', {}));
  $('btn-redo').addEventListener('click', () => sendControl('/api/redo', {}));
  $('btn-save').addEventListener('click', async () => {
    if (await sendControl('/api/save', {})) showToast('Saved', true);
  });
  $('btn-delete').addEventListener('click', deleteSelected);

  async function deleteSelected() {
    if (!state || state.selectedId === state.root.id) return;
    const elementId = state.selectedId;
    if (await sendControl('/api/remove', { elementId })) showToast('Deleted');
  }

  $('device').addEventListener('change', () => {
    const [width, height] = $('device').value.split('x').map(Number);
    sendControl('/api/viewport', { width, height });
  });

  document.querySelectorAll('.inspector-panel .tab').forEach((tab) => {
    tab.addEventListener('click', () => {
      setInspectorTab(tab.dataset.tab);
      if (drawerOpen) {
        activeDrawerTab = tab.dataset.tab;
        syncDrawerTabs();
      }
    });
  });

  window.addEventListener('keydown', (event) => {
    const tag = (event.target.tagName || '').toLowerCase();
    const typing = tag === 'input' || tag === 'textarea' || tag === 'select';
    const modifier = event.ctrlKey || event.metaKey;
    if (modifier && event.key.toLowerCase() === 's') { event.preventDefault(); $('btn-save').click(); return; }
    if (typing) return;
    if (modifier && event.key.toLowerCase() === 'z') {
      event.preventDefault();
      if (event.shiftKey) sendControl('/api/redo', {}); else sendControl('/api/undo', {});
    } else if (modifier && event.key.toLowerCase() === 'y') {
      event.preventDefault();
      sendControl('/api/redo', {});
    } else if (event.key === 'Delete' || event.key === 'Backspace') {
      deleteSelected();
    }
  });

  loadInitial();
})();
