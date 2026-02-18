import { mockState, mockGrid } from '../mockData'

function getCellStyle(char) {
  switch (char) {
    case '@': return 'bg-green-500 text-white'
    case '#': return 'bg-gray-600 text-gray-400'
    case '.': return 'bg-gray-800 text-gray-600'
    case '*': return 'bg-yellow-300 text-black'
    case '+': return 'bg-amber-900 text-white'
    case '-': return 'bg-amber-600 text-white'
    case 'B':
    case 'D':
    case 'C':
    case 'F': return 'bg-slate-700 text-sky-300'
    default:  return 'bg-gray-800 text-gray-500'
  }
}

const legendItems = [
  { char: '@', label: 'You',             color: 'text-green-500' },
  { char: '#', label: 'Wall',            color: 'text-gray-400' },
  { char: '.', label: 'Floor',           color: 'text-gray-600' },
  { char: '*', label: 'Star',            color: 'text-yellow-300' },
  { char: '+', label: 'Door (closed)',   color: 'text-amber-700' },
  { char: '-', label: 'Door (open)',     color: 'text-amber-500' },
  { char: 'B', label: 'Bed',            color: 'text-sky-300' },
  { char: 'C', label: 'Computer',       color: 'text-sky-300' },
  { char: 'D', label: 'Desk',           color: 'text-sky-300' },
  { char: 'F', label: 'Filing Cabinet', color: 'text-sky-300' },
]

function WorldView() {
  const statusFields = [
    { label: 'Position', value: `(${mockState.position.x}, ${mockState.position.y})` },
    { label: 'Building', value: mockState.building },
    { label: 'Mode',     value: mockState.agent_mode },
    { label: 'Time',     value: `${mockState.world_time} (${mockState.time_period})` },
    { label: 'Day',      value: mockState.world_day },
    { label: 'Tick',     value: mockState.tick },
  ]

  return (
    <div className="font-mono flex flex-col gap-4">
      {/* Section 1: Agent Status */}
      <div className="border border-gray-700 rounded-lg p-4 bg-gray-900">
        <h2 className="text-gray-100 text-lg font-bold mb-3">Agent Status</h2>
        <div className="grid grid-cols-2 gap-2 text-sm">
          {statusFields.map((field) => (
            <div key={field.label}>
              <span className="text-gray-400">{field.label}: </span>
              <span className="text-gray-100">{field.value}</span>
            </div>
          ))}
        </div>
      </div>

      {/* Section 2: Vision Grid */}
      <div className="border border-gray-700 rounded-lg p-4 bg-gray-900">
        <h2 className="text-gray-100 text-lg font-bold mb-3">Vision (5x5)</h2>
        <div className="grid grid-cols-5 gap-1">
          {mockGrid.flat().map((char, i) => (
            <div
              key={i}
              className={`w-14 h-14 rounded flex items-center justify-center text-lg font-bold ${getCellStyle(char)}`}
            >
              {char}
            </div>
          ))}
        </div>
      </div>

      {/* Section 3: Legend */}
      <div className="border border-gray-700 rounded-lg p-4 bg-gray-900">
        <h2 className="text-gray-100 text-lg font-bold mb-3">Legend</h2>
        <div className="grid grid-cols-2 gap-2 text-sm">
          {legendItems.map((item) => (
            <div key={item.char}>
              <span className={`${item.color} font-bold`}>{item.char}</span>
              <span className="text-gray-400"> = {item.label}</span>
            </div>
          ))}
        </div>
      </div>
    </div>
  )
}

export default WorldView
