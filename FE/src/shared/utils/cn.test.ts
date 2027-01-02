import { expect, test } from 'vitest'

import { cn } from '@/shared/utils/cn'

test('AC-4: cn joins only the truthy class names', () => {
  expect(cn('btn', false, null, undefined, 0, '', 'btn-active', { hidden: false, block: true })).toBe(
    'btn btn-active block',
  )
})
