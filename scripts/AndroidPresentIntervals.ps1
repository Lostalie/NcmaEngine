#Requires -Version 7.2
# Pure log reduction. Require an unbroken sequence on a single Vulkan surface.
function Measure-NcmaPresentIntervals([string[]]$Lines,[ValidateRange(1,1000000)][int]$FirstWindow=1) {
    $bins=[long[]]::new(501)
    $windows=$total=$micros=$max=$slow=$longest=0L
    foreach ($line in $Lines) {
        if ($line -notmatch 'NcmaMobile: pacing=') { continue }
        if ($line -notmatch 'pacing=(\d+) n=600 us=(\d+) maxUs=(\d+) slow=(\d+) longest=(\d+) halfMs=([0-9:,]+)$') {
            throw 'Truncated or malformed present histogram.'
        }
        $window=[long]$Matches[1]
        if ($window -ne $FirstWindow+$windows) { throw "Non-contiguous present window $window." }
        $windows++
        if ([long]$Matches[2] -lt [long]$Matches[3] -or [long]$Matches[3] -le 0 -or [long]$Matches[4] -gt 600) {
            throw 'Invalid present window duration or slow count.'
        }
        $micros+=[long]$Matches[2]
        $max=[Math]::Max($max,[long]$Matches[3])
        $slow+=[long]$Matches[4]
        $longest=[Math]::Max($longest,[long]$Matches[5])
        $sum=0L
        $previous=-1
        foreach ($part in $Matches[6].Split(',')) {
            if ($part -notmatch '^(\d+):([1-9]\d*)$') { throw 'Malformed present bin.' }
            $bin=[int]$Matches[1]
            $n=[long]$Matches[2]
            if ($bin -le $previous -or $bin -ge $bins.Length) { throw 'Unexpected present bin.' }
            $previous=$bin
            $sum+=$n
            $bins[$bin]+=$n
        }
        if ($sum -ne 600) { throw 'Incomplete present window.' }
        $total+=$sum
    }
    if (!$total -or !$micros -or $slow -gt $total -or $longest -gt $slow) { throw 'Invalid present samples.' }
    $output=[ordered]@{windows=$windows;intervals=$total;seconds=$micros/1e6;meanMs=$micros/1000/$total;
        maxMs=$max/1000;over30Hz=$slow;over30HzRatio=$slow/$total;longestOver30Hz=$longest;overflow=$bins[500]}
    foreach ($p in 50,95,99) {
        $target=[Math]::Ceiling($total*$p/100)
        $count=0L
        for ($b=0;$b -lt $bins.Length;$b++) {
            $count+=$bins[$b]
            if ($count -ge $target) {
                $output["p$($p)UpperMs"]=if ($b -lt 500) { $b/2 } else { $null }
                break
            }
        }
    }
    return $output
}
