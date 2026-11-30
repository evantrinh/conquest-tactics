// A stand-in battlefield and the state switches. Only for the mockup, none of it is translated to Unity.
(function () {
    var NS = 'http://www.w3.org/2000/svg';
    var heights = [
        [0,0,0,1,1,2,2,1,0,0],
        [0,0,1,1,2,3,3,2,1,0],
        [0,0,0,1,2,3,4,3,1,0],
        [0,0,0,0,1,2,3,2,1,0],
        [0,0,0,0,0,1,2,1,0,0],
        [0,0,0,0,0,0,1,0,0,0],
        [0,0,0,0,0,0,0,0,0,0],
        [0,0,0,0,0,0,0,0,0,0]
    ];
    var water = ['1,3', '2,3', '1,4', '2,4'];
    var W = 40, H = 20, STEP = 15, OX = 640, OY = 200;

    function top(x, y) {
        return { x: OX + (x - y) * W, y: OY + (x + y) * H - heights[y][x] * STEP };
    }

    var board = document.getElementById('board');
    function poly(points, fill) {
        var p = document.createElementNS(NS, 'polygon');
        p.setAttribute('points', points.map(function (q) { return q.join(','); }).join(' '));
        p.setAttribute('fill', fill);
        board.appendChild(p);
        return p;
    }

    var overlays = {
        move: ['0,6', '1,6', '3,6', '2,6', '1,5', '2,4', '3,5', '3,4', '1,7', '3,7', '4,6'],
        attack: ['2,4', '1,5', '3,5', '2,6'],
        aim: ['3,4', '3,5', '3,6', '1,4', '1,5', '1,6', '2,4', '2,6']
    };
    var mode = 'ally';

    function drawBoard() {
        board.innerHTML = '<defs>' + hatch('hm', '#4aa3e8') + hatch('ha', '#e0554a') + hatch('hk', '#f0a63a') + '</defs>';
        for (var s = 0; s < 18; s++) {
            for (var x = 0; x < 10; x++) {
                var y = s - x;
                if (y < 0 || y > 7) continue;
                var c = top(x, y), base = OY + (x + y) * H + 18;
                var wet = water.indexOf(x + ',' + y) >= 0;
                poly([[c.x - W, c.y], [c.x, c.y + H], [c.x, base + H], [c.x - W, base]], wet ? '#2b8fb0' : '#3d5a32');
                poly([[c.x + W, c.y], [c.x, c.y + H], [c.x, base + H], [c.x + W, base]], wet ? '#2680a0' : '#324a29');
                var face = [[c.x, c.y - H], [c.x + W, c.y], [c.x, c.y + H], [c.x - W, c.y]];
                var shade = wet ? '#3fb2d4' : ['#557a42', '#5d8548', '#68904f', '#739b57', '#7ea661'][heights[y][x]];
                poly(face, shade).setAttribute('stroke', 'rgba(0,0,0,0.18)');
                var key = x + ',' + y;
                if (mode === 'ally' && overlays.attack.indexOf(key) >= 0) poly(face, 'url(#ha)');
                else if (mode === 'ally' && overlays.move.indexOf(key) >= 0) poly(face, 'url(#hm)');
                if (mode === 'aim' && overlays.aim.indexOf(key) >= 0) poly(face, 'url(#hk)');
            }
        }
    }

    function hatch(id, color) {
        return '<pattern id="' + id + '" width="10" height="10" patternUnits="userSpaceOnUse" patternTransform="rotate(45)">' +
            '<rect width="5" height="10" fill="' + color + '" opacity="0.85"/></pattern>';
    }

    var units = [
        { id: 'guardian', x: 2, y: 5, hp: 70, sp: 3 },
        { id: 'ranger', x: 1, y: 6, hp: 100, sp: 4 },
        { id: 'cleric', x: 0, y: 6, hp: 24, sp: 2 },
        { id: 'herald', x: 2, y: 7, hp: 85, sp: 1 },
        { id: 'redGuardian', x: 7, y: 3, hp: 90, sp: 2, enemy: true },
        { id: 'redRanger', x: 6, y: 2, hp: 60, sp: 5, enemy: true },
        { id: 'redHealer', x: 6, y: 1, hp: 100, sp: 3, enemy: true }
    ];

    var tokens = document.getElementById('tokens');
    units.forEach(function (u) {
        var c = top(u.x, u.y);
        var el = document.createElement('div');
        el.className = 'token' + (u.enemy ? ' token--enemy' : '');
        el.style.left = c.x + 'px';
        el.style.top = c.y + 'px';
        var sp = '';
        for (var i = 0; i < 6; i++) sp += '<i class="' + (i < u.sp ? 'on' : '') + '"></i>';
        el.innerHTML = '<div class="token__body"></div><div class="overhead">' +
            '<div class="hp-bar' + (u.enemy ? ' hp-bar--enemy' : u.hp <= 30 ? ' hp-bar--low' : '') + '">' +
            '<div class="hp-bar__track"><div class="hp-bar__fill" style="width:' + u.hp + '%"></div></div></div>' +
            '<div class="overhead__sp">' + sp + '</div></div>';
        tokens.appendChild(el);
        u.screen = c;
    });

    function place(id, x, y) {
        var el = document.getElementById(id);
        el.style.left = x + 'px';
        el.style.top = y + 'px';
    }
    place('fan', units[0].screen.x, units[0].screen.y - 20);
    place('n1', units[4].screen.x - 14, units[4].screen.y - 108);
    place('n2', units[2].screen.x - 66, units[2].screen.y - 100);
    place('n3', units[3].screen.x - 20, units[3].screen.y + 8);

    // Skill ring: six arc segments, the same drawing the SkillRing element does
    function ring(filled, total) {
        var r = 28, c = 32, gap = 10, step = 360 / total, out = '<svg width="64" height="64">';
        for (var i = 0; i < total; i++) {
            var a = (-90 + i * step + gap / 2) * Math.PI / 180;
            var b = (-90 + (i + 1) * step - gap / 2) * Math.PI / 180;
            out += '<path d="M ' + (c + r * Math.cos(a)) + ' ' + (c + r * Math.sin(a)) +
                ' A ' + r + ' ' + r + ' 0 0 1 ' + (c + r * Math.cos(b)) + ' ' + (c + r * Math.sin(b)) +
                '" fill="none" stroke="' + (i < filled ? '#3fa6a0' : '#2a2830') + '" stroke-width="7"/>';
        }
        document.getElementById('ring').innerHTML = out + '</svg><div class="skill-ring__count">' + filled +
            '</div><div class="skill-ring__label">SP</div>';
    }

    function text(id, value) { document.getElementById(id).textContent = value; }
    function show(id, on) { document.getElementById(id).classList.toggle('hidden', !on); }

    function setState(state) {
        mode = state;
        var enemy = state === 'enemy';
        document.getElementById('card').classList.toggle('unit-card--enemy', enemy);
        document.getElementById('cardHpBar').classList.toggle('hp-bar--enemy', enemy);
        text('cardInitial', enemy ? 'R' : 'G');
        text('cardName', enemy ? 'Red Ranger' : 'Guardian');
        text('cardSubtitle', enemy ? 'ENEMY' : 'PLAYER / READY');
        text('cardHp', enemy ? '66' : '168');
        text('cardMaxHp', enemy ? '/ 110' : '/ 240');
        text('cardAttack', enemy ? '50' : '45');
        text('cardRange', enemy ? '2' : '1');
        text('skillName', enemy ? 'Snipe' : 'Sweep');
        text('skillText', enemy ? 'A heavy shot at one tile, 3 to 6 tiles away in a straight line.'
            : 'Hits every enemy in the 8 tiles around the caster.');
        ring(enemy ? 5 : 3, 6);

        var over = state === 'victory' || state === 'defeat';
        var open = over || state === 'pause';
        show('fan', state === 'ally');
        show('score', state === 'victory');
        document.getElementById('overlay').className = 'overlay' + (open ? ' overlay--' + state : ' hidden');
        text('bannerTitle', state === 'pause' ? 'PAUSED' : state === 'defeat' ? 'DEFEAT' : 'VICTORY');
        var buttons = state === 'pause' ? ['RESUME', 'RESTART', 'LEVEL SELECT', 'MAIN MENU']
            : state === 'victory' ? ['NEXT LEVEL', 'RETRY', 'LEVEL SELECT'] : ['RETRY', 'LEVEL SELECT'];
        document.getElementById('actions').innerHTML = buttons.map(function (label, i) {
            return '<button class="action shape-slant' + (i === 0 ? ' action--primary' : '') + '">' + label + '</button>';
        }).join('');
        document.getElementById('stage').classList.toggle('stage--enemy-turn', state === 'defeat');
        text('turnOwner', state === 'defeat' ? 'Enemy turn' : 'Your turn');
        drawBoard();

        document.querySelectorAll('[data-state]').forEach(function (b) {
            b.classList.toggle('on', b.dataset.state === state);
        });
    }

    document.querySelectorAll('[data-state]').forEach(function (b) {
        b.addEventListener('click', function () { setState(b.dataset.state); });
    });
    document.getElementById('menuButton').addEventListener('click', function () { setState('pause'); });
    document.getElementById('actions').addEventListener('click', function (e) {
        if (e.target.textContent === 'RESUME') setState('ally');
    });
    document.getElementById('toggleNumbers').addEventListener('click', function (e) {
        var on = e.target.classList.toggle('on');
        ['n1', 'n2', 'n3'].forEach(function (id) { show(id, on); });
    });

    function fit() {
        var scale = Math.min(1, document.documentElement.clientWidth / 1280);
        var stage = document.getElementById('stage');
        stage.style.transform = 'scale(' + scale + ')';
        stage.style.marginBottom = (720 * scale - 720) + 'px';
    }
    window.addEventListener('resize', fit);

    // A link such as battle.html#aim opens that state
    setState(location.hash.slice(1) || 'ally');
    fit();
})();
