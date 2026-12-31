(module
  (memory (export "memory") 1 1)
  (func (export "sum") (param $length i32) (result i32)
    (local $total i32)
    (block $done
      (loop $next
        (br_if $done (i32.eqz (local.get $length)))
        (local.set $length (i32.sub (local.get $length) (i32.const 1)))
        (local.set $total (i32.add (local.get $total) (i32.load8_u (local.get $length))))
        (br $next)))
    (local.get $total)))
