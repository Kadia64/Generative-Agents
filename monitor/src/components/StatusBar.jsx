export default function StatusBar() {
  return (
    <div className="flex items-center bg-gray-900 border-t border-gray-700 px-4 py-1.5 font-mono">
      <button className="bg-gray-600 text-white px-3 py-1 rounded text-xs">
        Connect
      </button>

      <span className="text-green-500 text-xs ml-3">Connected</span>

      <div className="h-4 w-px bg-gray-600 mx-3" />

      <span className="text-green-500 text-xs">Running</span>

      <div className="h-4 w-px bg-gray-600 mx-3" />

      <span className="text-gray-400 text-xs">Model: llama3.2:latest</span>

      <div className="h-4 w-px bg-gray-600 mx-3" />

      <span className="text-gray-400 text-xs">Decisions: 49</span>
    </div>
  );
}
