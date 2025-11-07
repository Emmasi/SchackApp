import { useCallback, useEffect, useState } from "react";
import { Chessboard } from "react-chessboard";

const API_BASE = "http://localhost:5234";

function ChessGame() {
  const [gameId, setGameId] = useState(null);
  const [fen, setFen] = useState("start");
  const [message, setMessage] = useState("");
  console.log(message)

  useEffect(() => {
    (async () => {
      const res = await fetch(`${API_BASE}/api/game?strength=5`, {
        method: "POST",
      });
      if (!res.ok) return;
      const data = await res.json();
      setGameId(data.gameId);
      setFen(data.fen);
    })();
  }, []);

  const onPieceDrop = useCallback(
    async (sourceSquare, targetSquare) => {
      console.log("♟️ drop:", sourceSquare, "→", targetSquare);

      if (!gameId) return false;

      const res = await fetch(`${API_BASE}/api/game/${gameId}/move`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          from: sourceSquare,
          to: targetSquare,
        }),
      });

      if (!res.ok) {
        console.error("backend svar:", res.status);
        setMessage("Ogiltigt drag! Försök igen.");
        setTimeout(() => setMessage(""), 3000);
        return false;
      }

      const data = await res.json();
      console.log("backend:", data);

      if (data.error) {
        return false;
      }
      if (data.fenAfterAi) {
        setFen(data.fenAfterAi);
        return true;
      }

      if (data.fenAfterPlayer) {
        setFen(data.fenAfterPlayer);
        return true;
      }
      return false;
    },
    [gameId, setFen]
  );

  return (
    <div style={{ width: 400 }} className="center">
      {message && (
        <div className="text-red-500 font-semibold my-2"><p style={{ color: "red" }}>{message}</p></div>
      )}
      <div data-testid="chessboard">
      <Chessboard
        id="main-board"
        position={fen}
        onPieceDrop={onPieceDrop}
        arePiecesDraggable={true}
      />
      </div>
    </div>
  );
}

export default ChessGame;
