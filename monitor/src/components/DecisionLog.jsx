import { mockDecisions } from '../mockData';

const actionColors = {
  SCAN: 'text-blue-400',
  PATHFIND: 'text-green-400',
  ARRIVED: 'text-yellow-400',
  ERROR: 'text-red-400',
  TIMEOUT: 'text-orange-400',
  WAIT: 'text-gray-400',
  SYSTEM: 'text-gray-500',
  RESULT: 'text-teal-400',
  INTERACT: 'text-purple-400',
  MOVE: 'text-indigo-400',
  FAILED: 'text-red-400',
};

export default function DecisionLog() {
  return (
    <div className="flex flex-col h-full font-mono">
      <div className="px-4 py-3 border-b border-gray-700 bg-gray-900 flex items-center justify-between">
        <span className="text-sm font-bold text-gray-200">Decision Log</span>
        <button className="text-xs text-gray-400 hover:text-gray-200">Clear</button>
      </div>
      <div className="flex-1 overflow-y-auto bg-gray-900 p-3">
        {mockDecisions.map((entry, i) => (
          <div key={i}>
            <div className="flex justify-between items-center">
              <div className="flex items-center gap-2">
                <span className="text-gray-500 text-xs">#{entry.num}</span>
                <span className={`text-xs font-bold ${actionColors[entry.action] || 'text-gray-400'}`}>
                  {entry.action}
                </span>
              </div>
              <span className="text-gray-500 text-xs">{entry.timestamp}</span>
            </div>
            <p className="text-gray-300 text-xs mt-1 leading-relaxed">{entry.thought}</p>
            <div className="border-b border-gray-800 my-2" />
          </div>
        ))}
      </div>
    </div>
  );
}
