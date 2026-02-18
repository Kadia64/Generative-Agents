import { mockMemories } from '../mockData'

function getImportanceStyle(importance) {
  if (importance >= 8) return 'text-green-500 font-bold'
  if (importance >= 5) return 'text-yellow-400 font-bold'
  return 'text-gray-400'
}

function MemoryTab() {
  return (
    <div className="font-mono flex flex-col gap-2">
      {/* Header */}
      <div className="flex items-center justify-between">
        <span className="text-sm text-gray-400">
          Memories: {mockMemories.length}
        </span>
        <button className="text-xs text-gray-400 border border-gray-600 rounded px-2 py-1 hover:text-gray-200 hover:border-gray-400 transition-colors">
          Clear
        </button>
      </div>

      {/* Memory List */}
      <div className="overflow-y-auto bg-gray-900 rounded-lg p-4 border border-gray-700">
        {mockMemories.map((memory, index) => (
          <div
            key={memory.id}
            className={`py-2 ${index < mockMemories.length - 1 ? 'border-b border-gray-800' : ''}`}
          >
            {/* Main line: index, importance, description */}
            <div className="text-sm">
              <span className="text-gray-500">
                [{String(memory.id).padStart(3, ' ')}]
              </span>{' '}
              <span className={getImportanceStyle(memory.importance)}>
                [{memory.importance}/10]
              </span>{' '}
              <span className="text-gray-200">{memory.description}</span>
            </div>

            {/* Meta line: created, accessed, type */}
            <div className="text-xs text-gray-500 ml-12 mt-0.5">
              created: {memory.created} | accessed: {memory.accessed} | type: {memory.type}
            </div>
          </div>
        ))}
      </div>
    </div>
  )
}

export default MemoryTab
