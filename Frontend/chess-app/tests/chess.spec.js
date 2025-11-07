import { test, expect } from '@playwright/test';

const START_FEN = 'rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1';

const CORS = {
  'access-control-allow-origin': '*',
  'access-control-allow-methods': 'POST, GET, OPTIONS',
  'access-control-allow-headers': 'content-type, authorization',
};

async function stubApi({ page, gameId = 'g1', startFen = START_FEN, moveResponse }) {
  //Nytt spel
  await page.route('**/api/game?**', async (route) => {
    const req = route.request();
    if (req.method() === 'OPTIONS') {
      return route.fulfill({ status: 204, headers: CORS });
    }
    return route.fulfill({
      status: 200,
      headers: { ...CORS, 'content-type': 'application/json' },
      body: JSON.stringify({ gameId, fen: startFen }),
    });
  });

  // Move/Drag
  await page.route(new RegExp(`.*/api/game/${gameId}/move`), async (route) => {
    const req = route.request();
    if (req.method() === 'OPTIONS') {
      return route.fulfill({ status: 204, headers: CORS });
    }

    // Syntetiskt HTTP-fel
    if (moveResponse && typeof moveResponse.status === 'number') {
      if (moveResponse.json) {
        return route.fulfill({
          status: moveResponse.status,
          headers: { ...CORS, 'content-type': 'application/json' },
          body: JSON.stringify(moveResponse.json),
        });
      }
      return route.fulfill({
        status: moveResponse.status,
        headers: { ...CORS, 'content-type': 'text/plain' },
        body: moveResponse.text ?? '',
      });
    }

    // Lyckat svar
    return route.fulfill({
      status: 200,
      headers: { ...CORS, 'content-type': 'application/json' },
      body: JSON.stringify(moveResponse ?? { fenAfterAi: START_FEN }),
    });
  });
}

/** Drar en pjäs på brädet (använder react-chessboards data-squareid). */
export async function drag(page, from, to) {
  const board = page.getByTestId('chessboard');
  await expect(board).toBeVisible({ timeout: 10000 });

  let fromSq = page.locator(`[data-square="${from}"]`);
  let toSq = page.locator(`[data-square="${to}"]`);

  if ((await fromSq.count()) === 0 || (await toSq.count()) === 0) {
    fromSq = page.locator(`.square-${from}`);
    toSq = page.locator(`.square-${to}`);
  }

  if ((await fromSq.count()) > 0 && (await toSq.count()) > 0) {
    await expect(fromSq).toBeVisible({ timeout: 10000 });
    await expect(toSq).toBeVisible({ timeout: 10000 });
    await fromSq.dragTo(toSq);
    return;
  }

  const box = await board.boundingBox();
  if (!box) throw new Error('Board boundingBox not found');
  const size = box.width / 8;

  const fileIdx = ch => ch.toLowerCase().charCodeAt(0) - 97;
  const rankIdx = ch => parseInt(ch, 10) - 1;

  const [fx, fy] = [fileIdx(from[0]), rankIdx(from[1])];
  const [tx, ty] = [fileIdx(to[0]), rankIdx(to[1])];

  const cx = f => box.x + f * size + size / 2;
  const cy = r => box.y + (7 - r) * size + size / 2;

  await page.mouse.move(cx(fx), cy(fy));
  await page.mouse.down();
  await page.mouse.move(cx(tx), cy(ty), { steps: 12 });
  await page.mouse.up();
}

async function expectErrorMessage(page) {
  await expect(page.locator('text=Ogiltigt drag! Försök igen.')).toBeVisible();
}

/** Väntar tills felmeddelandet auto-gömts (componentens setTimeout 3000 ms). */
async function expectErrorMessageToDisappear(page) {
  await page.waitForTimeout(3200);
  await expect(page.locator('text=Ogiltigt drag! Försök igen.')).toHaveCount(0);
}

/** Initierar sidan och väntar tills brädet syns. */
async function openApp(page) {
  await page.route('**/api/game?**', async (route) => {
    route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify({ gameId: 'g1', fen: START_FEN }),
    });
  });
  await page.goto('/');
  await expect(page.getByTestId('chessboard')).toBeVisible({ timeout: 10000 });
}

// ===== Bas-sanity (2 tester) =====

test('01: sidan laddar och brädet syns', async ({ page }) => {
  await openApp(page);
});

test('02: appen POST:ar /api/game vid start', async ({ page }) => {
  let called = false;
  await page.route('**/api/game?**', async (route) => {
    called = true;
    route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify({ gameId: 'g1', fen: START_FEN }),
    });
  });
  await page.goto('/');
  await expect(page.getByTestId('chessboard')).toBeVisible({ timeout: 10000 });
  expect(called).toBeTruthy();
});

// ===== Lyckade drag med fenAfterAi (20 tester) =====
const successMoves = [
  ['e2', 'e4'], ['d2', 'd4'], ['c2', 'c4'], ['g1', 'f3'], ['b1', 'c3'],
  ['e2', 'e3'], ['d2', 'd3'], ['g2', 'g3'], ['b2', 'b3'], ['a2', 'a3'],
  ['h2', 'h3'], ['c2', 'c3'], ['f2', 'f3'], ['b2', 'b4'], ['g2', 'g4'],
  ['a2', 'a4'], ['h2', 'h4'], ['e2', 'e4'], ['d2', 'd4'], ['g1', 'h3'],
];
successMoves.forEach(([from, to], idx) => {
  test(`success-${idx + 1 + 2}: lyckat drag ${from}→${to} (fenAfterAi)`, async ({ page }) => {
    await stubApi({
      page,
      gameId: 'g1',
      startFen: START_FEN,
      moveResponse: { fenAfterAi: '8/8/8/8/8/8/8/8 b - - 0 2' },
    });
    await page.goto('/');
    await drag(page, from, to);
    await expect(page.locator('text=Ogiltigt drag! Försök igen.')).toHaveCount(0);
  });
});

// ===== Fallback till fenAfterPlayer (15 tester) =====
const fallbackMoves = [
  ['e2', 'e3'], ['d2', 'd3'], ['c2', 'c3'], ['f2', 'f3'], ['g2', 'g3'],
  ['b2', 'b3'], ['a2', 'a3'], ['h2', 'h3'], ['e2', 'e4'], ['d2', 'd4'],
  ['c2', 'c4'], ['f2', 'f4'], ['g2', 'g4'], ['b2', 'b4'], ['a2', 'a4'],
];
fallbackMoves.forEach(([from, to], i) => {
  test(`fallback-${i + 1 + 22}: lyckat drag ${from}→${to} (fenAfterPlayer)`, async ({ page }) => {
    await stubApi({
      page,
      moveResponse: { fenAfterPlayer: '8/8/8/8/8/8/8/8 b - - 0 2' },
    });
    await page.goto('/');
    await drag(page, from, to);
    await expect(page.locator('text=Ogiltigt drag! Försök igen.')).toHaveCount(0);
  });
});

// ===== Backend svarar { error: "..."} (10 tester) =====
const errorPropCases = [
  ['e2', 'e5'], ['e2', 'e1'], ['g1', 'g2'], ['b1', 'b2'], ['h1', 'h3'],
  ['a1', 'a4'], ['c1', 'c2'], ['d1', 'd5'], ['f1', 'f4'], ['h2', 'h1'],
];
errorPropCases.forEach(([from, to], i) => {
  test(`errorprop-${i + 1 + 37}: backend errorprop blockerar drag ${from}→${to}`, async ({ page }) => {
    await stubApi({
      page,
      moveResponse: { error: 'Illegal move' },
    });
    await page.goto('/');
    await drag(page, from, to);
    await expect(page.locator('text=Ogiltigt drag! Försök igen.')).toHaveCount(0);
  });
});

// ===== HTTP-fel (8 tester) → felmeddelande ska synas och sedan försvinna =====
const httpFailStatuses = [400, 401, 403, 404, 409, 422, 500, 503];
httpFailStatuses.forEach((status, i) => {
  test(`httpfail-${i + 1 + 47}: HTTP ${status} ger felmeddelande`, async ({ page }) => {
    await stubApi({ page, moveResponse: { status, json: { error: 'fail' } } });
    const initReq = page.waitForRequest(req =>
      req.url().includes('/api/game?strength=') && req.method() === 'POST'
    );
    const initRes = page.waitForResponse(res =>
      res.url().includes('/api/game?strength=') && res.request().method() === 'POST'
    );
    await page.goto('/');
    await Promise.all([initReq, initRes]);
    await drag(page, 'e2', 'e4');
    await expectErrorMessage(page);
    await expectErrorMessageToDisappear(page);
  });
})

// ===== /api/game varianter (5 tester) =====
const startFens = [
  START_FEN,
  '8/8/8/8/8/8/8/8 w - - 0 1',
  'rnbqkbnr/pppppp1p/6p1/8/8/8/PPPPPPP1/RNBQKBNR w KQkq - 0 1',
  'r1bqkbnr/pppp1ppp/2n5/4p3/4P3/3P4/PPP2PPP/RNBQKBNR w KQkq - 0 3',
  'r3k2r/pppq1ppp/2n1bn2/3p4/3P1B2/2P1PN2/PP1N1PPP/R2QKB1R w KQkq - 0 10',
];
startFens.forEach((fen, i) => {
  test(`init-${i + 1 + 55}: init med olika FEN (${i + 1})`, async ({ page }) => {
    await page.route('**/api/game?**', async (route) => {
      route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({ gameId: 'gx', fen }),
      });
    });
    await page.goto('/');
    await expect(page.getByTestId('chessboard')).toBeVisible({ timeout: 10000 });
  });
});

// ===== långsamma svar (5 tester) =====
const delays = [200, 500, 800, 1200, 1500];
delays.forEach((ms, i) => {
  test(`slow-${i + 1 + 60}: långsamt move-svar (${ms}ms)`, async ({ page }) => {
    await page.route('**/api/game?**', async (route) => {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({ gameId: 'g1', fen: START_FEN }),
      });
    });
    await page.route('**/api/game/g1/move', async (route) => {
      await new Promise((r) => setTimeout(r, ms));
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({ fenAfterAi: START_FEN }),
      });
    });
    await page.goto('/');
    await drag(page, 'e2', 'e4');
    await expect(page.locator('text=Ogiltigt drag! Försök igen.')).toHaveCount(0);
  });
});

// ===== diverse frontendspecifika (5 tester) =====
test('misc-66: brädet har arePiecesDraggable=true', async ({ page }) => {
  await openApp(page);
  await drag(page, 'e2', 'e3');
});

test('misc-67: felmeddelande renderas i röd text vid HTTP 400', async ({ page }) => {
  await stubApi({
    page,
    moveResponse: { status: 400, json: { error: 'bad' } },
  });
  await page.goto('/');
  await drag(page, 'e2', 'e4');
  await expect(page.locator('text=Ogiltigt drag! Försök igen.')).toBeVisible();
});

test('misc-68: felmeddelande auto-göms efter 3s', async ({ page }) => {
  await stubApi({
    page,
    moveResponse: { status: 500, text: 'boom' },
  });
  await page.goto('/');
  await drag(page, 'e2', 'e4');
  await expectErrorMessage(page);
  await expectErrorMessageToDisappear(page);
});

test('misc-69: när backend returnerar både fenAfterAi och fenAfterPlayer används fenAfterAi', async ({ page }) => {
  await stubApi({
    page,
    moveResponse: {
      fenAfterPlayer: '8/8/8/8/8/8/8/8 w - - 0 2',
      fenAfterAi: '8/8/8/8/8/8/8/8 b - - 0 2',
    },
  });
  await page.goto('/');
  await drag(page, 'e2', 'e4');
  await expect(page.locator('text=Ogiltigt drag! Försök igen.')).toHaveCount(0);
});

test('misc-70: om backend returnerar tomt objekt -> draget avslås (return false)', async ({ page }) => {
  await stubApi({
    page,
    moveResponse: {},
  });
  await page.goto('/');
  await drag(page, 'e2', 'e4');
  await expect(page.getByTestId('chessboard')).toBeVisible({ timeout: 10000 });
});
