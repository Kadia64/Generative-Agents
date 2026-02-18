import { mockServerLog } from '../mockData';

function getLineColor(line) {
  const lower = line.toLowerCase();
  if (lower.includes('[protocol]') || lower.includes('error')) return 'text-red-300';
  if (lower.includes('action:')) return 'text-green-300';
  if (lower.includes('pathfind')) return 'text-yellow-300';
  if (lower.includes('[server]') || lower.includes('[tcpserver]') || lower.includes('[actionregistry]')) return 'text-sky-400';
  return 'text-slate-400';
}

export default function ServerLogTab() {
  return (
    <div className="flex flex-col h-full font-mono">
      <div className="flex items-center justify-between mb-2">
        <span className="text-sm text-gray-400">Messages: {mockServerLog.length}</span>
        <button className="text-xs text-gray-400 hover:text-gray-200">Clear</button>
      </div>
      <div className="bg-slate-950 rounded-lg p-4 border border-gray-700 overflow-y-auto flex-1 text-sm font-mono">
        {mockServerLog.map((line, i) => (
          <div key={i} className={`py-0.5 ${getLineColor(line)}`}>
            {line}
          </div>
        ))}
      </div>
    </div>
  );
}
