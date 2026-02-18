import { mockNetworkMessages } from '../mockData'

export default function NetworkTab() {
  return (
    <div className="flex flex-col h-full min-h-0 p-3 font-mono">
      {/* Header */}
      <div className="flex items-center justify-between mb-2">
        <span className="text-sm text-gray-400">
          Messages: {mockNetworkMessages.length}
        </span>
        <button className="text-xs text-gray-400 hover:text-gray-200 border border-gray-600 rounded px-2 py-0.5">
          Clear
        </button>
      </div>

      {/* Message Log */}
      <div className="flex-1 min-h-0 overflow-y-auto bg-gray-900 rounded-lg p-4 border border-gray-700">
        {mockNetworkMessages.map((msg, index) => {
          const isOutgoing = msg.direction === 'out'
          return (
            <div key={index} className="mb-3">
              <div className="flex items-center gap-2">
                <span className="text-gray-500 text-xs">[{msg.timestamp}]</span>
                <span className={`font-bold ${isOutgoing ? 'text-blue-400' : 'text-green-400'}`}>
                  {isOutgoing ? '-->' : '<--'}
                </span>
              </div>
              <pre className={`text-xs mt-1 ml-4 ${isOutgoing ? 'text-blue-300' : 'text-green-300'}`}>
                {JSON.stringify(msg.message, null, 2)}
              </pre>
            </div>
          )
        })}
      </div>
    </div>
  )
}
