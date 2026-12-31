(() => {
    const svgNs = 'http://www.w3.org/2000/svg';
    const $ = id => document.getElementById(id);

    const panel = $('tree-panel');
    const treeSteps = $('tree-steps');
    const speed = $('speed');
    const host = $('tree-host');
    const status = $('tree-status');
    const errorBox = $('tree-error');
    const input = JSON.parse(panel.dataset.input);

    let runId = 0;
    let debounceTimer;

    const sleep = ms => new Promise(resolve => setTimeout(resolve, ms));
    const format = value => Number(value).toFixed(4);
    const stepDelay = () => Number(speed.max) + Number(speed.min) - Number(speed.value);

    function svg(name, attributes = {}, text) {
        const node = document.createElementNS(svgNs, name);
        for (const [key, value] of Object.entries(attributes)) node.setAttribute(key, value);
        if (text !== undefined) node.textContent = text;
        return node;
    }

    async function fetchTree(steps) {
        const response = await fetch('/api/visual/tree', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ ...input, Steps: steps }),
        });
        const json = await response.json();
        if (!response.ok) {
            const validation = Object.values(json.errors ?? {}).flat().join(' ');
            throw new Error(json.detail || validation || json.title || 'The tree could not be built.');
        }
        return json;
    }

    function arrowMarker() {
        const defs = svg('defs');
        const marker = svg('marker', {
            id: 'arrow', viewBox: '0 0 10 10', refX: '9', refY: '5',
            markerWidth: '7', markerHeight: '7', orient: 'auto-start-reverse',
        });
        marker.append(svg('path', { d: 'M 0 0 L 10 5 L 0 10 z', class: 'arrow-head' }));
        defs.append(marker);
        return defs;
    }

    function drawEdge(layer, edge, duration) {
        const line = svg('line', {
            x1: edge.x1, y1: edge.y1, x2: edge.x2, y2: edge.y2,
            class: `edge ${edge.isUp ? 'up' : 'down'}`,
        });
        layer.append(line);
        if (duration === 0) {
            line.setAttribute('marker-end', 'url(#arrow)');
            return;
        }
        const length = Math.hypot(edge.x2 - edge.x1, edge.y2 - edge.y1);
        line.style.strokeDasharray = `${length}`;
        line.style.strokeDashoffset = `${length}`;
        line.style.transition = `stroke-dashoffset ${duration}ms ease-out`;
        requestAnimationFrame(() => requestAnimationFrame(() => { line.style.strokeDashoffset = '0'; }));
        setTimeout(() => line.setAttribute('marker-end', 'url(#arrow)'), duration);
    }

    function buildNodes(diagram, layer) {
        const nodes = new Map();
        for (const node of diagram.nodes) {
            const group = svg('g', { class: `node hidden${node.isTerminal ? ' terminal' : ''}` });
            group.append(svg('title', {}, node.tooltip));
            group.append(svg('rect', { x: node.x, y: node.y, width: diagram.nodeWidth, height: diagram.nodeHeight, rx: 6 }));
            group.append(svg('text', { x: node.x + 8, y: node.y + 16 }, node.spotLabel));
            const value = svg('text', { x: node.x + 8, y: node.y + 32, class: 'value pending' }, 'V ?');
            group.append(value);
            layer.append(group);
            nodes.set(`${node.step}:${node.upMoves}`, { group, value });
        }
        return nodes;
    }

    async function animate(diagram, id, instant) {
        const alive = () => id === runId;
        const wait = ms => (instant ? Promise.resolve() : sleep(ms));
        const { steps, up, down, upProbability } = diagram.parameters;

        const canvas = svg('svg', {
            class: 'tree', role: 'img', 'aria-label': 'Binomial tree',
            width: diagram.width, height: diagram.height, viewBox: `0 0 ${diagram.width} ${diagram.height}`,
        });
        const edgeLayer = svg('g');
        const nodeLayer = svg('g');
        canvas.append(arrowMarker(), edgeLayer, nodeLayer);
        host.replaceChildren(canvas);

        const nodes = buildNodes(diagram, nodeLayer);
        const reveal = key => nodes.get(key).group.classList.remove('hidden');
        reveal('0:0');

        for (let step = 0; step < steps; step++) {
            status.textContent = `Growing the tree, step ${step} → ${step + 1}: each price moves up ×${format(up)} or down ×${format(down)}.`;
            for (const edge of diagram.edges.filter(e => e.step === step)) {
                if (!alive()) return;
                const duration = instant ? 0 : stepDelay();
                drawEdge(edgeLayer, edge, duration);
                await wait(duration);
                reveal(`${step + 1}:${edge.toUpMoves}`);
            }
        }

        for (let step = steps; step >= 0; step--) {
            status.textContent = step === steps
                ? 'At expiry every node is worth its payoff.'
                : `Rolling back step ${step}: value = discounted (p = ${format(upProbability)}) average of the two next nodes${diagram.isAmerican ? ', or exercise now if that is worth more' : ''}.`;
            const level = diagram.nodes.filter(n => n.step === step).sort((a, b) => b.upMoves - a.upMoves);
            for (const data of level) {
                if (!alive()) return;
                const node = nodes.get(`${data.step}:${data.upMoves}`);
                node.value.textContent = data.valueLabel;
                node.value.classList.remove('pending');
                node.group.classList.add('valued');
                if (data.exercisedEarly) node.group.classList.add('exercised');
                await wait(stepDelay() / 2);
            }
        }

        const exercised = diagram.nodes.filter(n => n.exercisedEarly).length;
        status.textContent = `Done: the root value ${format(diagram.rootValue)} is the ${steps}-step tree price` +
            (diagram.isAmerican ? `, with early exercise at ${exercised} node${exercised === 1 ? '' : 's'}.` : '.');
    }

    async function refresh(instant = false) {
        const id = ++runId;
        errorBox.hidden = true;
        try {
            const diagram = await fetchTree(Number(treeSteps.value));
            if (id === runId) await animate(diagram, id, instant);
        } catch (error) {
            if (id !== runId) return;
            errorBox.textContent = error.message;
            errorBox.hidden = false;
        }
    }

    treeSteps.addEventListener('input', () => {
        $('tree-steps-value').textContent = treeSteps.value;
        clearTimeout(debounceTimer);
        debounceTimer = setTimeout(() => refresh(), 350);
    });
    $('replay').addEventListener('click', () => refresh());
    $('show-all').addEventListener('click', () => refresh(true));

    refresh();
})();
