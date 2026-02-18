export default function TopBar() {
  return (
    <div className="flex items-center justify-between bg-gray-900 border-b border-gray-700 px-4 py-2 font-mono">
      <span className="text-sm font-bold text-gray-300">Generative Agents</span>
      <div className="flex items-center gap-2">
        <button className="bg-green-600 hover:bg-green-700 text-white text-xs px-3 py-1 rounded">
          Start Agent
        </button>
        <button className="bg-red-900 text-red-400 text-xs px-3 py-1 rounded opacity-50 cursor-not-allowed" disabled>
          Stop Agent
        </button>
      </div>
    </div>
  );
}
